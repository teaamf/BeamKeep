using System.Globalization;
using System.Text;

namespace BeamKeep.Core;

public static class UrlNormalizer
{
    public static bool TryNormalize(string? value, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(value) || value.Length > Limits.MaxUrlChars || value.Any(char.IsControl) || value.Contains('\\')) return false;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) ||
            string.IsNullOrEmpty(parsed.Host) || !string.IsNullOrEmpty(parsed.UserInfo)) return false;
        try
        {
            var builder = new UriBuilder(parsed) { Host = parsed.IdnHost.ToLowerInvariant().TrimEnd('.') };
            uri = builder.Uri;
            return true;
        }
        catch (UriFormatException) { return false; }
    }
}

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

public static class RoutingEngine
{
    public static RoutingDecision Resolve(CapturePayload capture, AppConfiguration config, string? destinationId = null)
    {
        if (CapturePolicy.Validate(capture) is { } captureError) return new(RoutingStatus.Rejected, ErrorCode: captureError);
        if (config.SchemaVersion != 1 || config.Revision < 1 || config.Destinations is null || config.Rules is null ||
            config.Destinations.Any(d => d is null || string.IsNullOrWhiteSpace(d.Id) || string.IsNullOrWhiteSpace(d.Label) || string.IsNullOrWhiteSpace(d.AdapterId) || string.IsNullOrWhiteSpace(d.Mode)) ||
            config.Rules.Any(r => r is null || string.IsNullOrWhiteSpace(r.Id) || !ValidHost(r.Host) || !config.Destinations.Any(d => d.Id == r.DestinationId)) ||
            config.Rules.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count() != config.Rules.Count ||
            (config.DefaultDestinationId is { } defaultId && !config.Destinations.Any(d => d.Id == defaultId)) ||
            config.Destinations.Select(d => d.Id).Distinct(StringComparer.Ordinal).Count() != config.Destinations.Count)
            return new(RoutingStatus.Rejected, ErrorCode: "invalid_configuration");
        RoutingDecision Select(string id)
        {
            var destination = config.Destinations.SingleOrDefault(d => d.Id == id);
            return destination is null ? new(RoutingStatus.Rejected, ErrorCode: "unknown_destination") : new(RoutingStatus.Resolved, destination);
        }
        if (destinationId is not null) return Select(destinationId);
        // Rules are ordered: the first enabled match wins. A present opaque frame never inherits its containing page host.
        if (UrlNormalizer.TryNormalize(capture.FrameUrl ?? capture.PageUrl, out var source))
        {
            var match = config.Rules.FirstOrDefault(r => r.Enabled && Matches(source!.IdnHost, r));
            if (match is not null) return Select(match.DestinationId) with { MatchedRuleId = match.Id };
        }
        return config.DefaultDestinationId is { } fallback ? Select(fallback) : new(RoutingStatus.NeedsDestination);
    }
    public static bool ValidHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host) || host.Contains('/') || host.Contains(':') || host.Any(char.IsWhiteSpace)) return false;
        try { return Uri.CheckHostName(new IdnMapping().GetAscii(host.TrimEnd('.'))) != UriHostNameType.Unknown; }
        catch (ArgumentException) { return false; }
    }
    public static bool TryParseRuleHost(string? input, out string host)
    {
        host = "";
        if (string.IsNullOrWhiteSpace(input) || input.Length > Limits.MaxUrlChars || input.Any(char.IsControl)) return false;
        var candidate = input.Trim();
        if (UrlNormalizer.TryNormalize(candidate, out var url)) candidate = url!.IdnHost;
        candidate = candidate.TrimEnd('.');
        if (!ValidHost(candidate)) return false;
        try { host = new IdnMapping().GetAscii(candidate).ToLowerInvariant(); return true; }
        catch (ArgumentException) { return false; }
    }
    private static bool Matches(string host, RoutingRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.Host)) return false;
        string configured;
        try { configured = new IdnMapping().GetAscii(rule.Host.TrimEnd('.')).ToLowerInvariant(); }
        catch (ArgumentException) { return false; }
        return host.Equals(configured, StringComparison.OrdinalIgnoreCase) ||
            rule.IncludeSubdomains && host.EndsWith("." + configured, StringComparison.OrdinalIgnoreCase);
    }
}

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
}


