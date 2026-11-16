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
