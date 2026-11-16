namespace BeamKeep.Core;

public static class CapturePolicy
{
    public const int MaxTextLength = Limits.MaxCaptureTextChars;
    public static string? Validate(CapturePayload? capture)
    {
        if (capture is null || capture.OperationId == Guid.Empty) return "invalid_capture";
        if (string.IsNullOrWhiteSpace(capture.Text) || capture.Text.Length > MaxTextLength || capture.Text.Contains('\0')) return "invalid_text";
        if (capture.Title is null || capture.Title.Length > Limits.MaxTitleChars || capture.Title.Contains('\0')) return "invalid_title";
        if (!UrlNormalizer.TryNormalize(capture.PageUrl, out _)) return "invalid_page_url";
        if (capture.FrameUrl is { } frame && (frame.Length > Limits.MaxUrlChars || frame.Any(char.IsControl))) return "invalid_frame_url";
        if (capture.CapturedAt == default) return "invalid_timestamp";
        return null;
    }
}
