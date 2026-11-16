using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed class NativeSession
{
    private readonly ConfigurationStore configurationStore;
    private readonly Func<DestinationProfile, DestinationLocation, CapturePayload, string, LocalWriteResult> deliver;

    public NativeSession(ConfigurationStore configurationStore) : this(configurationStore, LocalMarkdownAdapter.Deliver) { }

    // Tests inject adapter faults here; production always uses the Markdown adapter.
    internal NativeSession(ConfigurationStore configurationStore, Func<DestinationProfile, DestinationLocation, CapturePayload, string, LocalWriteResult> deliver) =>
        (this.configurationStore, this.deliver) = (configurationStore, deliver);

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
                await WriteAsync(output, new(1, Guid.Empty, Rejected, ErrorCodes.InvalidMessageSize), cancellationToken);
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
            { response = new(1, requestId, Rejected, ErrorCodes.InvalidMessage); }
            finally { Array.Clear(message); }
            await WriteAsync(output, response, cancellationToken);
        }
    }

    // Check order is protocol behavior: version, request ID, operation shape, then
    // configuration, capture validity, route and finally journaled delivery.
    public NativeResponse Handle(NativeRequest request)
    {
        if (request.ProtocolVersion != 1) return Reject(request, ErrorCodes.UnsupportedProtocol);
        if (request.RequestId == Guid.Empty) return Reject(request, ErrorCodes.InvalidRequestId);
        if (request.Operation == "handshake")
            return request.Capture is null && request.DestinationId is null && request.OperationId is null ? new(1, request.RequestId, Ready) : Reject(request, ErrorCodes.InvalidMessage);
        if (request.Operation == "status") return HandleStatus(request);
        if (request.OperationId is not null) return Reject(request, ErrorCodes.InvalidMessage);
        if (request.Operation is not ("capture" or "destinations")) return Reject(request, ErrorCodes.UnknownOperation);
        if (request.Operation == "destinations" && (request.Capture is not null || request.DestinationId is not null)) return Reject(request, ErrorCodes.InvalidMessage);
        var (configuration, loadError) = LoadConfiguration();
        if (configuration is null) return Reject(request, loadError!);
        var summaries = configuration.Routing.Destinations.Select(d => new DestinationSummary(d.Id, d.Label)).ToArray();
        if (request.Operation == "destinations") return new(1, request.RequestId, Ready, Destinations: summaries);
        return HandleCapture(request, configuration, summaries);
    }

    private static NativeResponse Reject(NativeRequest request, string error) =>
        new(1, request.RequestId, Rejected, error, OperationId: request.OperationId ?? request.Capture?.OperationId);

    // Read-only receipt lookup. It never receives or resends a passage.
    private NativeResponse HandleStatus(NativeRequest request)
    {
        if (request.OperationId is not { } id || id == Guid.Empty || request.Capture is not null || request.DestinationId is not null)
            return Reject(request, ErrorCodes.InvalidMessage);
        var outcome = new OperationJournal(configurationStore.DataDirectory).Status(id);
        return new(1, request.RequestId, outcome.Status, outcome.ErrorCode, OperationId: id, EvidenceScope: "localFilesystem");
    }

    private (WindowsConfiguration? Configuration, string? Error) LoadConfiguration()
    {
        try { return (configurationStore.Load(), null); }
        catch (BeamKeepException ex) { return (null, ex.Code); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return (null, ErrorCodes.InvalidConfiguration); }
    }

    private NativeResponse HandleCapture(NativeRequest request, WindowsConfiguration configuration, DestinationSummary[] summaries)
    {
        if (CapturePolicy.Validate(request.Capture) is { } error) return Reject(request, error.ToUpperInvariant());
        var capture = request.Capture!;
        if (StrictUtf8.GetByteCount(capture.Text) > Limits.MaxSelectionUtf8Bytes) return Reject(request, ErrorCodes.SelectionTooLarge);
        var route = RoutingEngine.Resolve(capture, configuration.Routing, request.DestinationId);
        if (route.Status == RoutingStatus.NeedsDestination)
            return new(1, request.RequestId, NeedsDestination, Destinations: summaries, OperationId: capture.OperationId);
        if (route.Status != RoutingStatus.Resolved || route.Destination is null)
            return Reject(request, route.ErrorCode?.ToUpperInvariant() ?? ErrorCodes.NoRoute);
        var destination = route.Destination;
        var location = configuration.Locations.Single(x => x.DestinationId == destination.Id);
        var (result, replay) = Deliver(capture, destination, location, configuration.Routing.Revision);
        // A historical receipt must not name a destination's newly edited label.
        return new(1, request.RequestId, result.Status, result.ErrorCode, replay ? null : destination.Label, capture.OperationId);
    }

    // The journal intent is durable before the adapter runs. After that point every
    // failure is unknown, never a known rejection, so the browser does not resend.
    private (LocalWriteResult Result, bool Replay) Deliver(CapturePayload capture, DestinationProfile destination, DestinationLocation location, int revision)
    {
        bool enteredAdapter = false, replay = false;
        try
        {
            using var delivery = new OperationJournal(configurationStore.DataDirectory).Begin(capture, destination, revision);
            if (delivery.Previous is { } previous) { replay = true; return (previous, replay); }
            enteredAdapter = true;
            LocalWriteResult result;
            // Any adapter exception, listed or not, leaves the write state unknown.
            try { result = deliver(destination, location, capture, configurationStore.DataDirectory); }
            catch (Exception) { result = new(Unknown, ErrorCodes.DeliveryInterrupted); }
            return (delivery.Complete(result), false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        { return (new(enteredAdapter ? Unknown : Rejected, ErrorCodes.JournalUnavailable), replay); }
        catch (BeamKeepException ex) { return (new(enteredAdapter ? Unknown : Rejected, ex.Code), replay); }
        // An unlisted journal exception may follow a durable intent, so it is never a known rejection.
        catch (Exception) { return (new(Unknown, ErrorCodes.JournalUnavailable), replay); }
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

