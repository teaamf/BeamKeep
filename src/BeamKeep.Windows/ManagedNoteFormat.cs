using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BeamKeep.Core;

namespace BeamKeep.Windows;

// Experimental managed-append format. Hashes detect alteration, not an authenticated author.
public static class ManagedNoteFormat
{
    public const int MaximumNoteBytes = 16 * 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static byte[] Header(string key)
    {
        if (key.Length != 64 || key.Any(c => !"0123456789abcdef".Contains(c))) throw new ArgumentException("invalid_source_key");
        return Utf8.GetBytes($"<!-- beamkeep-source-v1:{key} -->\n");
    }
    public static byte[] Start(string key) => Header(key);
    public static byte[] Block(Guid operationId, byte[] rendered)
    {
        if (operationId == Guid.Empty || rendered.Length is 0 or > Limits.MaxRenderedCaptureBytes) throw new ArgumentException("invalid_capture");
        var digest = Convert.ToHexString(SHA256.HashData(rendered)).ToLowerInvariant();
        var prefix = Utf8.GetBytes($"<!-- beamkeep-capture-v1:{operationId:N}:{rendered.Length.ToString(CultureInfo.InvariantCulture)}:{digest} -->\n");
        var suffix = Utf8.GetBytes("\n<!-- beamkeep-capture-end -->\n");
        return [.. prefix, .. rendered, .. suffix];
    }
    public static IReadOnlySet<Guid> Inspect(byte[] note, string key)
    {
        var header = Header(key);
        if (note.Length > MaximumNoteBytes || !note.AsSpan().StartsWith(header)) throw new BeamKeepException(ErrorCodes.ManagedNoteChanged);
        int offset = header.Length;
        var operations = new HashSet<Guid>();
        var suffix = Utf8.GetBytes("\n<!-- beamkeep-capture-end -->\n");
        while (offset < note.Length)
        {
            int newline = Array.IndexOf(note, (byte)'\n', offset);
            if (newline < 0 || newline - offset > 200) throw new BeamKeepException(ErrorCodes.ManagedNoteIncomplete);
            string line;
            try { line = Utf8.GetString(note, offset, newline - offset); }
            catch (DecoderFallbackException) { throw new BeamKeepException(ErrorCodes.ManagedNoteChanged); }
            const string prefix = "<!-- beamkeep-capture-v1:";
            if (!line.StartsWith(prefix, StringComparison.Ordinal) || !line.EndsWith(" -->", StringComparison.Ordinal)) throw new BeamKeepException(ErrorCodes.ManagedNoteChanged);
            var parts = line[prefix.Length..^4].Split(':');
            if (parts.Length != 3 || !Guid.TryParseExact(parts[0], "N", out var id) || id == Guid.Empty || !operations.Add(id) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int length) || length is <= 0 or > Limits.MaxRenderedCaptureBytes)
                throw new BeamKeepException(ErrorCodes.ManagedNoteChanged);
            offset = newline + 1;
            if (length > note.Length - offset || suffix.Length > note.Length - offset - length) throw new BeamKeepException(ErrorCodes.ManagedNoteIncomplete);
            var digest = Convert.ToHexString(SHA256.HashData(note.AsSpan(offset, length))).ToLowerInvariant();
            if (digest != parts[2] || !note.AsSpan(offset + length, suffix.Length).SequenceEqual(suffix)) throw new BeamKeepException(ErrorCodes.ManagedNoteChanged);
            offset += length + suffix.Length;
        }
        return operations;
    }
}
