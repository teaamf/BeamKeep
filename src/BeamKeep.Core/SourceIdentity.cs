using System.Security.Cryptography;
using System.Text;

namespace BeamKeep.Core;

// Versioned page identity for managed append notes; original capture URLs remain provenance.
public sealed record SourceIdentity(int Version, string CanonicalUrl, string Key)
{
    public static SourceIdentity FromUrl(string url)
    {
        if (!UrlNormalizer.TryNormalize(url, out var parsed)) throw new ArgumentException("invalid_source_url", nameof(url));
        var canonical = new UriBuilder(parsed!) { Fragment = "" }.Uri.AbsoluteUri;
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("beamkeep-source-v1\n" + canonical))).ToLowerInvariant();
        return new(1, canonical, key);
    }
}
