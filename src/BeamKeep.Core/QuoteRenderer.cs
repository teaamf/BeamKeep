using System.Globalization;
using System.Text;

namespace BeamKeep.Core;

public static class QuoteRenderer
{
    // Escape Markdown and HTML so selected text cannot become embeds, links, or active markup.
    private static string Escape(string value)
    {
        var result = new StringBuilder();
        foreach (var c in value)
        {
            if (c == '&') result.Append("&amp;");
            else if (c == '<') result.Append("&lt;");
            else if (c == '>') result.Append("&gt;");
            else if ("\\`*_{}[]()#+-.!|~=".Contains(c)) result.Append('\\').Append(c);
            else if (!char.IsControl(c) || c == '\t') result.Append(c);
        }
        return result.ToString();
    }
    public static string Render(CapturePayload capture)
    {
        if (CapturePolicy.Validate(capture) is { } error) throw new ArgumentException(error, nameof(capture));
        UrlNormalizer.TryNormalize(capture.PageUrl, out var page);
        var result = new StringBuilder();
        foreach (var line in capture.Text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) result.Append("> ").Append(Escape(line)).Append('\n');
        result.Append("\nSource: [").Append(Escape(string.IsNullOrWhiteSpace(capture.Title) ? page!.Host : capture.Title)).Append("](<").Append(page!.AbsoluteUri.Replace(">", "%3E").Replace("<", "%3C")).Append(">)\n");
        if (capture.FrameUrl is { } frame) { UrlNormalizer.TryNormalize(frame, out var normalized); result.Append("Frame: ").Append(normalized is null ? Escape(frame).Replace(":", "&#58;") : "<" + normalized.AbsoluteUri.Replace(">", "%3E").Replace("<", "%3C") + ">").Append('\n'); }
        result.Append("Captured: ").Append(capture.CapturedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)).Append('\n');
        return result.ToString();
    }

    public static string RenderDesktop(string text, string title, DateTimeOffset capturedAt)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > Limits.MaxCaptureTextChars || text.Contains('\0'))
            throw new ArgumentException("invalid_text", nameof(text));
        if (title is null || title.Length > Limits.MaxTitleChars || title.Contains('\0'))
            throw new ArgumentException("invalid_title", nameof(title));
        if (capturedAt == default)
            throw new ArgumentException("invalid_timestamp", nameof(capturedAt));
        var result = new StringBuilder();
        foreach (var line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) result.Append("> ").Append(Escape(line)).Append('\n');
        result.Append("\nSource: ");
        if (!string.IsNullOrWhiteSpace(title)) result.Append(Escape(title.Trim())).Append(" (Desktop quick capture)\n");
        else result.Append("Desktop quick capture\n");
        result.Append("Captured: ").Append(capturedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)).Append('\n');
        return result.ToString();
    }
}
