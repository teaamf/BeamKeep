using System.Text;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

// The first destination implementation writes ordinary Markdown. "obsidian" remains
// an alias for saved developer configurations; neither name promises remote sync.
public static class LocalMarkdownAdapter
{
    public const string Id = "markdown";
    public static bool Supports(string adapterId) => adapterId is Id or "obsidian";

    public static LocalWriteResult Deliver(DestinationProfile destination, DestinationLocation location, CapturePayload capture, string? dataDirectory = null)
    {
        if (!Supports(destination.AdapterId)) return new(Rejected, ErrorCodes.UnsupportedAdapter);
        if (!WriteModes.Supports(destination.Mode)) return new(Rejected, ErrorCodes.UnsupportedWriteMode);
        if (destination.Mode == WriteModes.ExistingNote && dataDirectory is null) return new(Rejected, ErrorCodes.SetupRequired);
        SourceIdentity? source = null;
        if (destination.Mode == WriteModes.GroupBySource)
        {
            var url = capture.FrameUrl ?? capture.PageUrl;
            if (!UrlNormalizer.TryNormalize(url, out _)) return new(Rejected, ErrorCodes.UnsupportedAppendSource);
            source = SourceIdentity.FromUrl(url);
        }
        var bytes = new UTF8Encoding(false, true).GetBytes(QuoteRenderer.Render(capture));
        try
        {
            return destination.Mode == WriteModes.ExistingNote
                ? SafeVault.AppendExisting(location, capture.OperationId, bytes, dataDirectory!)
                : source is null
                ? SafeVault.Create(location, capture.OperationId, bytes)
                : SafeVault.Append(location, source.Key, capture.OperationId, bytes);
        }
        finally { Array.Clear(bytes); }
    }
}
