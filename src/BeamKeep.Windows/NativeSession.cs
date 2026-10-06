using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;

namespace BeamKeep.Windows;

public sealed class NativeSession(ConfigurationStore configurationStore)
{
    public const int MaximumRequestBytes = 524_288;
    // Covers every valid 100-destination configuration, including JSON-escaped Unicode.
    // Below the browser's 1 MiB native-host response limit.
    public const int MaximumResponseBytes = 262_144;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public async Task RunAsync(Stream input, Stream output, CancellationToken cancellationToken = default)
    {
        var prefix = new byte[4];
        while (!cancellationToken.IsCancellationRequested)
        {
            int read = await input.ReadAsync(prefix.AsMemory(0, 1), cancellationToken);
            if (read == 0) return;
            try { await input.ReadExactlyAsync(prefix.AsMemory(1, 3), cancellationToken); }
            catch (EndOfStreamException) { return; }
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(prefix);
            if (length is 0 or > MaximumRequestBytes)
            {
                await WriteAsync(output, new(1, Guid.Empty, "rejected", "INVALID_MESSAGE_SIZE"), cancellationToken);
                return;
            }
            byte[] message = new byte[length];
            try { await input.ReadExactlyAsync(message, cancellationToken); }
            catch (EndOfStreamException) { Array.Clear(message); return; }
            catch { Array.Clear(message); throw; }
            NativeResponse response;
            Guid requestId = Guid.Empty;
            try
            {
                var json = StrictUtf8.GetString(message);
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
                StrictJson.CheckDuplicates(document.RootElement);
                var request = document.RootElement.Deserialize<NativeRequest>(ConfigurationStore.JsonOptions)
                    ?? throw new JsonException("Missing request.");
                requestId = request.RequestId;
                response = Handle(request);
            }
            catch (Exception ex) when (ex is JsonException or DecoderFallbackException or ArgumentException)
            { response = new(1, requestId, "rejected", "INVALID_MESSAGE"); }
            finally { Array.Clear(message); }
            await WriteAsync(output, response, cancellationToken);
        }
    }

    public NativeResponse Handle(NativeRequest request)
    {
        NativeResponse Reject(string error) => new(1, request.RequestId, "rejected", error, OperationId: request.OperationId ?? request.Capture?.OperationId);
        if (request.ProtocolVersion != 1) return Reject("UNSUPPORTED_PROTOCOL");
        if (request.RequestId == Guid.Empty) return Reject("INVALID_REQUEST_ID");
        if (request.Operation == "handshake")
            return request.Capture is null && request.DestinationId is null && request.OperationId is null ? new(1, request.RequestId, "ready") : Reject("INVALID_MESSAGE");
        if (request.Operation == "status")
        {
            if (request.OperationId is not { } id || id == Guid.Empty || request.Capture is not null || request.DestinationId is not null)
                return Reject("INVALID_MESSAGE");
            var outcome = new OperationJournal(configurationStore.DataDirectory).Status(id);
            return new(1, request.RequestId, outcome.Status, outcome.ErrorCode, OperationId: id, EvidenceScope: "localFilesystem");
        }
        if (request.OperationId is not null) return Reject("INVALID_MESSAGE");
        if (request.Operation is not ("capture" or "destinations")) return Reject("UNKNOWN_OPERATION");
        if (request.Operation == "destinations" && (request.Capture is not null || request.DestinationId is not null)) return Reject("INVALID_MESSAGE");
        WindowsConfiguration configuration;
        try { configuration = configurationStore.Load(); }
        catch (BeamKeepException ex) { return Reject(ex.Code); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return Reject("INVALID_CONFIGURATION"); }
        var summaries = configuration.Routing.Destinations.Select(d => new DestinationSummary(d.Id, d.Label)).ToArray();
        if (request.Operation == "destinations") return new(1, request.RequestId, "ready", Destinations: summaries);
        if (CapturePolicy.Validate(request.Capture) is { } error) return Reject(error.ToUpperInvariant());
        var capture = request.Capture!;
        if (StrictUtf8.GetByteCount(capture.Text) > 262_144) return Reject("SELECTION_TOO_LARGE");
        var route = RoutingEngine.Resolve(capture, configuration.Routing, request.DestinationId);
        if (route.Status == RoutingStatus.NeedsDestination)
            return new(1, request.RequestId, "needsDestination", Destinations: summaries, OperationId: capture.OperationId);
        if (route.Status != RoutingStatus.Resolved || route.Destination is null)
            return Reject(route.ErrorCode?.ToUpperInvariant() ?? "NO_ROUTE");
        var destination = route.Destination;
        var location = configuration.Locations.Single(x => x.DestinationId == destination.Id);
        LocalWriteResult result;
        bool enteredAdapter = false, replay = false;
        try
        {
            using var delivery = new OperationJournal(configurationStore.DataDirectory).Begin(capture, destination, configuration.Routing.Revision);
            if (delivery.Previous is { } previous) { result = previous; replay = true; }
            else
            {
                enteredAdapter = true;
                try { result = LocalMarkdownAdapter.Deliver(destination, location, capture, configurationStore.DataDirectory); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or BeamKeepException)
                { result = new("unknown", "DELIVERY_INTERRUPTED"); }
                result = delivery.Complete(result);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        { result = new(enteredAdapter ? "unknown" : "rejected", "JOURNAL_UNAVAILABLE"); }
        catch (BeamKeepException ex) { result = new(enteredAdapter ? "unknown" : "rejected", ex.Code); }
        // A historical receipt must not name a destination's newly edited label.
        return new(1, request.RequestId, result.Status, result.ErrorCode, replay ? null : destination.Label, capture.OperationId);
    }

    private static async Task WriteAsync(Stream stream, NativeResponse response, CancellationToken cancellationToken)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(response, ConfigurationStore.JsonOptions);
        if (bytes.Length > MaximumResponseBytes) throw new InvalidOperationException("Response limit exceeded.");
        byte[] prefix = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(prefix, (uint)bytes.Length);
        await stream.WriteAsync(prefix, cancellationToken);
        await stream.WriteAsync(bytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}

