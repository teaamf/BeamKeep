using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed partial class OperationJournal
{
    // Test seam: invoked at each compaction step so a test can stop the process state there.
    [ThreadStatic] internal static Action<string>? CompactionStep;
    private static readonly object SegmentCacheLock = new();
    private static (string Key, Dictionary<Guid, byte[]> Records)? segmentCache;

    // Seals completed live records into a new segment. The shipped host never calls this:
    // this release only reads segments, so a later host that compacts can be rolled back to
    // it without re-opening replay (design §6). Runs under the journal mutex.
    internal int Compact(int maximumRecords = 10_000)
    {
        using var dataGuard = SafeVault.GuardDirectory(dataDirectory);
        string directory = Path.Combine(dataDirectory, "operations-v1");
        if (!Directory.Exists(directory)) return 0;
        using var guard = SafeVault.GuardDirectory(directory);
        using var held = NamedLock.Acquire("Journal", directory, ErrorCodes.JournalBusy);
        byte[] key = ReadKey(directory, create: false);
        try
        {
            string segments = Path.Combine(directory, SegmentsDirectory);
            Directory.CreateDirectory(segments);
            using var segmentsGuard = SafeVault.GuardDirectory(segments);
            var (entries, sealedRecords) = LoadManifest(directory, key);
            // A crash can leave a .tmp file or one unlisted segment whose records are all still live.
            // Only those are removed; any other unexplained file stops compaction instead.
            foreach (var file in Directory.EnumerateFiles(segments))
            {
                string name = Path.GetFileName(file);
                if (name.Equals(ManifestName, StringComparison.OrdinalIgnoreCase) || entries.Any(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
                if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) { File.Delete(file); continue; }
                if (!IsSegmentName(name) || !RecordsStillLive(file, directory)) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
                File.Delete(file);
            }
            var batch = new List<(Guid Id, string File, byte[] Bytes)>(); var sealedDuplicates = new List<string>();
            foreach (var file in Directory.EnumerateFiles(directory, "*.jsonl").Order(StringComparer.Ordinal))
            {
                if (batch.Count >= maximumRecords) break;
                if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out var id)) continue;
                var bytes = ReadFileBytes(file);
                // Only complete, authenticated records move; interrupted ones stay live and unknown.
                if (bytes is null || bytes.Count(b => b == (byte)'\n') != 2 || ReadRecord(bytes, id, key).Intent is null) continue;
                if (sealedRecords.TryGetValue(id, out var sealedBytes))
                {
                    // A crash during deletion left this copy; drop it only if it is identical.
                    if (sealedBytes.AsSpan().SequenceEqual(bytes)) sealedDuplicates.Add(file);
                    continue;
                }
                batch.Add((id, file, bytes));
            }
            if (batch.Count > 0)
            {
                string name = $"seg-{entries.Length + 1:D6}.jsonl";
                byte[] segment = Encoding.UTF8.GetBytes(string.Concat(batch.Select(b =>
                    JsonSerializer.Serialize(new SegmentRecord(b.Id, Convert.ToBase64String(b.Bytes)), Options) + "\n")));
                if (segment.Length > MaximumSegmentBytes || sealedRecords.Count + batch.Count > MaximumCompactedOperations)
                    throw new BeamKeepException(ErrorCodes.JournalFull);
                WriteDurably(Path.Combine(segments, name + ".tmp"), segment);
                CompactionStep?.Invoke("segment-written");
                MoveDurably(Path.Combine(segments, name + ".tmp"), Path.Combine(segments, name), replace: false);
                CompactionStep?.Invoke("segment-renamed");
                SegmentEntry[] next = [.. entries, new(name, batch.Count, Convert.ToHexString(SHA256.HashData(segment)))];
                WriteDurably(Path.Combine(segments, ManifestName + ".tmp"),
                    JsonSerializer.SerializeToUtf8Bytes(new Manifest(2, next, ManifestMac(key, next)), Options));
                // Write-through: live records are deleted next, so the new manifest must be durable first.
                MoveDurably(Path.Combine(segments, ManifestName + ".tmp"), Path.Combine(segments, ManifestName), replace: true);
                CompactionStep?.Invoke("manifest-replaced");
            }
            foreach (var file in batch.Select(b => b.File).Concat(sealedDuplicates))
            {
                File.Delete(file);
                CompactionStep?.Invoke("live-record-deleted");
            }
            return batch.Count;
        }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    private static void WriteDurably(string file, byte[] bytes)
    {
        if (File.Exists(file)) File.Delete(file);
        using var stream = SafeVault.OpenDataFile(file, create: true, write: true);
        stream.Write(bytes); stream.Flush(true);
    }

    private static string ManifestMac(byte[] key, SegmentEntry[] entries) =>
        Mac(key, Encoding.UTF8.GetBytes("beamkeep-manifest-v1\n" + JsonSerializer.Serialize(entries, Options)));

    private static void MoveDurably(string source, string destination, bool replace)
    {
        // Raw Win32 call: use the extended form so a deep data directory is not limited to MAX_PATH.
        if (!MoveFileEx(@"\\?\" + Path.GetFullPath(source), @"\\?\" + Path.GetFullPath(destination), MoveFileWriteThrough | (replace ? MoveFileReplaceExisting : 0)))
            throw new IOException("Journal rename failed.", System.Runtime.InteropServices.Marshal.GetHRForLastWin32Error());
    }

    private static bool IsSegmentName(string name) =>
        System.Text.RegularExpressions.Regex.IsMatch(name, @"^seg-\d{6}\.jsonl$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    // True only when every record in an unlisted segment is still present live, byte for byte,
    // so deleting the segment cannot lose the only copy of any operation.
    private static bool RecordsStillLive(string segmentFile, string directory)
    {
        try
        {
            var lines = new UTF8Encoding(false, true).GetString(ReadBounded(segmentFile, MaximumSegmentBytes)).Split('\n');
            if (lines[^1] != "") return false;
            foreach (var line in lines[..^1])
            {
                var record = Parse<SegmentRecord>(line);
                var live = ReadFileBytes(Path.Combine(directory, $"{record.OperationId:N}.jsonl"));
                if (live is null || !live.AsSpan().SequenceEqual(Convert.FromBase64String(record.Record))) return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or IOException or BeamKeepException or ArgumentException or NullReferenceException or DecoderFallbackException)
        { return false; }
    }

    // Null when nothing has ever been compacted. Any inconsistency throws JOURNAL_UNAVAILABLE,
    // including sealed files without their manifest: they may hold the only copy of a record.
    private static Dictionary<Guid, byte[]>? LoadSegments(string directory, byte[] key)
    {
        string segments = Path.Combine(directory, SegmentsDirectory);
        if (!Directory.Exists(segments)) return null;
        if (!File.Exists(Path.Combine(segments, ManifestName)))
        {
            if (Directory.EnumerateFiles(segments).Any(f => IsSegmentName(Path.GetFileName(f)))) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
            return null;
        }
        var (entries, records) = LoadManifest(directory, key);
        // Only the next segment can be legitimately unlisted (a stop before its manifest). Any other
        // unlisted segment means the manifest is older than the history, so nothing is "not found".
        string next = $"seg-{entries.Length + 1:D6}.jsonl";
        foreach (var file in Directory.EnumerateFiles(segments))
        {
            string name = Path.GetFileName(file);
            if (IsSegmentName(name) && !name.Equals(next, StringComparison.OrdinalIgnoreCase) &&
                !entries.Any(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
        }
        return records;
    }

    private const uint MoveFileReplaceExisting = 0x1, MoveFileWriteThrough = 0x8;
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool MoveFileEx(string existing, string replacement, uint flags);

    private static (SegmentEntry[] Entries, Dictionary<Guid, byte[]> Records) LoadManifest(string directory, byte[] key)
    {
        string segments = Path.Combine(directory, SegmentsDirectory);
        string manifestFile = Path.Combine(segments, ManifestName);
        if (!File.Exists(manifestFile)) return ([], []);
        try
        {
            using var guard = SafeVault.GuardDirectory(segments);
            var utf8 = new UTF8Encoding(false, true);
            var manifest = Parse<Manifest>(utf8.GetString(ReadBounded(manifestFile, MaximumManifestBytes)));
            if (manifest.JournalVersion != 2 || manifest.Segments is null || !TagMatches(manifest.Mac, ManifestMac(key, manifest.Segments)))
                throw new BeamKeepException(ErrorCodes.JournalUnavailable);
            // Cache by manifest MAC and each segment's size and write time: a changed file is re-verified.
            string cacheKey = directory + "|" + manifest.Mac + "|" + string.Join(",", manifest.Segments.Select(e =>
            {
                var info = new FileInfo(Path.Combine(segments, e.Name));
                return info.Exists ? $"{info.Length}:{info.LastWriteTimeUtc.Ticks}" : "missing";
            }));
            lock (SegmentCacheLock) if (segmentCache is { } cached && cached.Key == cacheKey) return (manifest.Segments, cached.Records);
            var records = new Dictionary<Guid, byte[]>();
            for (int i = 0; i < manifest.Segments.Length; i++)
            {
                var entry = manifest.Segments[i];
                if (entry.Name != $"seg-{i + 1:D6}.jsonl" || entry.Records < 1) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
                byte[] bytes = ReadBounded(Path.Combine(segments, entry.Name), MaximumSegmentBytes);
                if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new BeamKeepException(ErrorCodes.JournalUnavailable);
                var lines = utf8.GetString(bytes).Split('\n');
                if (lines[^1] != "" || lines.Length - 1 != entry.Records) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
                foreach (var line in lines[..^1])
                {
                    var record = Parse<SegmentRecord>(line);
                    if (!records.TryAdd(record.OperationId, Convert.FromBase64String(record.Record))) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
                }
            }
            lock (SegmentCacheLock) segmentCache = (cacheKey, records);
            return (manifest.Segments, records);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or IOException or UnauthorizedAccessException or ArgumentException or NullReferenceException or DecoderFallbackException)
        { throw new BeamKeepException(ErrorCodes.JournalUnavailable); }
    }

    private static byte[] ReadBounded(string file, int maximum)
    {
        using var stream = SafeVault.OpenDataFile(file, create: false, write: false);
        if (stream.Length is <= 0 || stream.Length > maximum) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
        byte[] bytes = new byte[(int)stream.Length]; stream.ReadExactly(bytes);
        return bytes;
    }
}
