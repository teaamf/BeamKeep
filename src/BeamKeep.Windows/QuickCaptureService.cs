using System.Text;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed record QuickCaptureRequest(Guid OperationId, string Text, string? Title, string? PageUrl, string? DestinationId, DateTimeOffset CapturedAt);

public sealed record QuickCaptureOutcome(string Status, string? ErrorCode, string? DestinationLabel, string? CreatedFileName);

// Explicit user-invoked desktop capture service (no clipboard monitoring, no web bypass).
public static class QuickCaptureService
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static QuickCaptureOutcome Deliver(ConfigurationStore store, QuickCaptureRequest request)
    {
        if (request.OperationId == Guid.Empty) return new(Rejected, ErrorCodes.InvalidCapture, null, null);
        if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > Limits.MaxCaptureTextChars || request.Text.Contains('\0'))
            return new(Rejected, ErrorCodes.InvalidText, null, null);
        int textBytes;
        try { textBytes = StrictUtf8.GetByteCount(request.Text); }
        catch (EncoderFallbackException) { return new(Rejected, ErrorCodes.InvalidText, null, null); }
        if (textBytes > Limits.MaxSelectionUtf8Bytes)
            return new(Rejected, ErrorCodes.SelectionTooLarge, null, null);
        string title = (request.Title ?? "").Trim();
        if (title.Length > Limits.MaxTitleChars || title.Contains('\0'))
            return new(Rejected, ErrorCodes.InvalidTitle, null, null);
        try { StrictUtf8.GetByteCount(title); }
        catch (EncoderFallbackException) { return new(Rejected, ErrorCodes.InvalidTitle, null, null); }
        if (request.CapturedAt == default)
            return new(Rejected, ErrorCodes.InvalidTimestamp, null, null);

        WindowsConfiguration configuration;
        try { configuration = store.Load(); }
        catch (BeamKeepException ex) { return new(Rejected, ex.Code, null, null); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException)
        { return new(Rejected, ErrorCodes.InvalidConfiguration, null, null); }

        if (configuration.Routing.Destinations.Count == 0)
            return new(Rejected, ErrorCodes.SetupRequired, null, null);

        string? destinationId = string.IsNullOrWhiteSpace(request.DestinationId) ? null : request.DestinationId;
        if (!string.IsNullOrWhiteSpace(request.PageUrl))
        {
            if (!UrlNormalizer.TryNormalize(request.PageUrl.Trim(), out var normalized))
                return new(Rejected, ErrorCodes.InvalidPageUrl, null, null);
            var webCapture = new CapturePayload(request.OperationId, request.Text, normalized!.AbsoluteUri, null, title, request.CapturedAt);
            var route = RoutingEngine.Resolve(webCapture, configuration.Routing, destinationId);
            if (route.Status == RoutingStatus.NeedsDestination)
                return new(NeedsDestination, ErrorCodes.NoRoute, null, null);
            if (route.Status != RoutingStatus.Resolved || route.Destination is null)
                return new(Rejected, route.ErrorCode?.ToUpperInvariant() ?? ErrorCodes.NoRoute, null, null);
            var destination = route.Destination;
            var location = configuration.Locations.Single(x => x.DestinationId == destination.Id);
            var (result, replay) = DeliverWeb(store.DataDirectory, webCapture, destination, location, configuration.Routing.Revision);
            string? fileName = result.Status == Confirmed && destination.Mode == WriteModes.Create
                ? $"capture-{request.OperationId:N}.md"
                : result.Status == Confirmed && destination.Mode == WriteModes.GroupBySource
                ? $"source-v1-{SourceIdentity.FromUrl(webCapture.PageUrl).Key}.md"
                : null;
            return new(result.Status, result.ErrorCode, replay ? null : destination.Label, fileName);
        }

        DestinationProfile? target;
        if (destinationId is not null)
        {
            target = configuration.Routing.Destinations.SingleOrDefault(d => d.Id == destinationId);
            if (target is null) return new(Rejected, ErrorCodes.UnknownDestination, null, null);
        }
        else if (configuration.Routing.DefaultDestinationId is { } defaultId)
        {
            target = configuration.Routing.Destinations.SingleOrDefault(d => d.Id == defaultId);
            if (target is null) return new(Rejected, ErrorCodes.InvalidConfiguration, null, null);
        }
        else
        {
            return new(NeedsDestination, ErrorCodes.NoRoute, null, null);
        }

        if (target.Mode == WriteModes.GroupBySource)
            return new(Rejected, ErrorCodes.UnsupportedAppendSource, null, null);

        var targetLocation = configuration.Locations.Single(x => x.DestinationId == target.Id);
        var (desktopResult, desktopReplay) = DeliverDesktopLocal(store.DataDirectory, request.OperationId, request.Text, title, request.CapturedAt, target, targetLocation, configuration.Routing.Revision);
        string? created = desktopResult.Status == Confirmed && target.Mode == WriteModes.Create
            ? $"capture-{request.OperationId:N}.md"
            : null;
        return new(desktopResult.Status, desktopResult.ErrorCode, desktopReplay ? null : target.Label, created);
    }

    public static (LocalWriteResult Result, string? CreatedFileName) DeliverTestCapture(
        ConfigurationStore store,
        DestinationProfile destination,
        DestinationLocation location,
        int revision,
        Guid? operationId = null)
    {
        if (destination.Mode == WriteModes.ExistingNote)
            return (new(Rejected, ErrorCodes.UnsupportedWriteMode), null);
        var opId = operationId is { } provided && provided != Guid.Empty ? provided : Guid.NewGuid();
        string testUrl = destination.Mode == WriteModes.GroupBySource
            ? $"https://beamkeep-test.invalid/setup-check/{opId:N}"
            : "https://beamkeep-test.invalid/setup-check";
        var capture = new CapturePayload(opId, "BeamKeep test capture — safe to remove.", testUrl, null, "BeamKeep setup test", DateTimeOffset.UtcNow);
        var (result, _) = DeliverWeb(store.DataDirectory, capture, destination, location, revision);
        string? fileName = result.Status != Confirmed ? null
            : destination.Mode == WriteModes.GroupBySource
            ? $"source-v1-{SourceIdentity.FromUrl(testUrl).Key}.md"
            : $"capture-{opId:N}.md";
        return (result, fileName);
    }

    private static (LocalWriteResult Result, bool Replay) DeliverWeb(string dataDirectory, CapturePayload capture, DestinationProfile destination, DestinationLocation location, int revision)
    {
        bool enteredAdapter = false, replay = false;
        try
        {
            using var delivery = new OperationJournal(dataDirectory).Begin(capture, destination, revision);
            if (delivery.Previous is { } previous) { replay = true; return (previous, replay); }
            enteredAdapter = true;
            LocalWriteResult result;
            try { result = LocalMarkdownAdapter.Deliver(destination, location, capture, dataDirectory); }
            catch (Exception) { result = new(Unknown, ErrorCodes.DeliveryInterrupted); }
            return (delivery.Complete(result), false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        { return (new(enteredAdapter ? Unknown : Rejected, ErrorCodes.JournalUnavailable), replay); }
        catch (BeamKeepException ex) { return (new(enteredAdapter ? Unknown : Rejected, ex.Code), replay); }
        catch (Exception) { return (new(Unknown, ErrorCodes.JournalUnavailable), replay); }
    }

    private static (LocalWriteResult Result, bool Replay) DeliverDesktopLocal(string dataDirectory, Guid operationId, string text, string title, DateTimeOffset capturedAt, DestinationProfile destination, DestinationLocation location, int revision)
    {
        bool enteredAdapter = false, replay = false;
        try
        {
            using var delivery = new OperationJournal(dataDirectory).BeginDesktop(operationId, text, title, capturedAt, destination, revision);
            if (delivery.Previous is { } previous) { replay = true; return (previous, replay); }
            enteredAdapter = true;
            LocalWriteResult result;
            byte[] bytes = [];
            try
            {
                bytes = StrictUtf8.GetBytes(QuoteRenderer.RenderDesktop(text, title, capturedAt));
                result = destination.Mode == WriteModes.ExistingNote
                    ? SafeVault.AppendExisting(location, operationId, bytes, dataDirectory)
                    : SafeVault.Create(location, operationId, bytes);
            }
            catch (Exception) { result = new(Unknown, ErrorCodes.DeliveryInterrupted); }
            finally { Array.Clear(bytes); }
            return (delivery.Complete(result), false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        { return (new(enteredAdapter ? Unknown : Rejected, ErrorCodes.JournalUnavailable), replay); }
        catch (BeamKeepException ex) { return (new(enteredAdapter ? Unknown : Rejected, ex.Code), replay); }
        catch (Exception) { return (new(Unknown, ErrorCodes.JournalUnavailable), replay); }
    }
}
