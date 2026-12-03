using System.Globalization;

namespace BeamKeep.Core;

public static class RoutingEngine
{
    public static RoutingDecision Resolve(CapturePayload capture, AppConfiguration config, string? destinationId = null)
    {
        if (CapturePolicy.Validate(capture) is { } captureError)
            return new(RoutingStatus.Rejected, ErrorCode: captureError,
                ReasonCode: captureError is "invalid_page_url" or "invalid_frame_url" ? "INVALID_URL" : "INVALID_CAPTURE");
        if (config.SchemaVersion != 1 || config.Revision < 1 || config.Destinations is null || config.Rules is null ||
            config.Destinations.Any(d => d is null || string.IsNullOrWhiteSpace(d.Id) || string.IsNullOrWhiteSpace(d.Label) || string.IsNullOrWhiteSpace(d.AdapterId) || string.IsNullOrWhiteSpace(d.Mode)) ||
            config.Rules.Any(r => r is null || string.IsNullOrWhiteSpace(r.Id) || !ValidHost(r.Host) || !config.Destinations.Any(d => d.Id == r.DestinationId)) ||
            config.Rules.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count() != config.Rules.Count ||
            HasDuplicatePredicate(config.Rules) ||
            (config.DefaultDestinationId is { } defaultId && !config.Destinations.Any(d => d.Id == defaultId)) ||
            config.Destinations.Select(d => d.Id).Distinct(StringComparer.Ordinal).Count() != config.Destinations.Count)
            return new(RoutingStatus.Rejected, ErrorCode: "invalid_configuration", ReasonCode: "CONFIG_INVALID");
        RoutingDecision Select(string id, string reasonCode)
        {
            var destination = config.Destinations.SingleOrDefault(d => d.Id == id);
            return destination is null
                ? new(RoutingStatus.Rejected, ErrorCode: "unknown_destination", ReasonCode: "UNKNOWN_PROFILE")
                : new(RoutingStatus.Resolved, destination, ReasonCode: reasonCode);
        }
        if (destinationId is not null) return Select(destinationId, "EXPLICIT_CHOICE");
        // Rules are ordered: the first enabled match wins. A present opaque frame never inherits its containing page host.
        if (UrlNormalizer.TryNormalize(capture.FrameUrl ?? capture.PageUrl, out var source))
        {
            var match = config.Rules.FirstOrDefault(r => r.Enabled && Matches(source!.IdnHost, r));
            if (match is not null) return Select(match.DestinationId, "RULE_MATCH") with { MatchedRuleId = match.Id };
        }
        return config.DefaultDestinationId is { } fallback ? Select(fallback, "DEFAULT") : new(RoutingStatus.NeedsDestination, ReasonCode: "NEEDS_CHOICE");
    }
    public static bool TryCanonicalizeHost(string? host, out string canonical)
    {
        canonical = "";
        if (!ValidHost(host)) return false;
        try { canonical = new IdnMapping().GetAscii(host!.TrimEnd('.')).ToLowerInvariant(); return true; }
        catch (ArgumentException) { return false; }
    }
    public static bool HasDuplicatePredicate(IReadOnlyList<RoutingRule> rules)
    {
        var seen = new HashSet<(string Host, bool IncludeSubdomains)>();
        foreach (var rule in rules)
        {
            if (rule is null || !TryCanonicalizeHost(rule.Host, out var host)) continue;
            if (!seen.Add((host, rule.IncludeSubdomains))) return true;
        }
        return false;
    }
    public static bool WouldDuplicatePredicate(IReadOnlyList<RoutingRule> rules, string? domainPattern, bool includeSubdomains, string? ignoreRuleId = null)
    {
        if (!TryParseRuleHost(domainPattern, out var canonical)) return false;
        foreach (var rule in rules)
        {
            if (rule is null || rule.Id == ignoreRuleId) continue;
            if (TryCanonicalizeHost(rule.Host, out var existingHost) &&
                existingHost == canonical &&
                rule.IncludeSubdomains == includeSubdomains)
                return true;
        }
        return false;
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
