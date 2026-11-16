using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

// One immutable intent plus one appended terminal record. A torn terminal record
// resolves UNKNOWN. An intent is flushed before entering ANY destination adapter.
// Do not expire records: removing one removes cross-destination replay protection.
public sealed class OperationJournal(string dataDirectory)
{
    public const int MaximumOperations = 50_000;
    public const int MaximumRecordBytes = 4096;
    // Journal v2 sealed segments (docs/production/JOURNAL_COMPACTION_DESIGN.md).
    // About 780 bytes per sealed record, all loaded and hashed per host process: 250,000 is
    // roughly 200 MB. Raising it needs an indexed reader first (design §5).
    public const int MaximumCompactedOperations = 250_000;
    private const int MaximumSegmentBytes = 64 * 1024 * 1024, MaximumManifestBytes = 1024 * 1024;
    private const string SegmentsDirectory = "segments", ManifestName = "MANIFEST.json";
    private sealed record SegmentEntry(string Name, int Records, string Sha256);
    private sealed record Manifest(int JournalVersion, SegmentEntry[] Segments, string Mac);
    private sealed record SegmentRecord(Guid OperationId, string Record);
    private static readonly JsonSerializerOptions Options = new(ConfigurationStore.JsonOptions) { WriteIndented = false };
    private sealed record Intent(int JournalVersion, Guid OperationId, string Fingerprint, string DestinationId, int ConfigRevision, string Mode, DateTimeOffset StartedAtUtc);
    private sealed record Terminal(string Status, string? ErrorCode, DateTimeOffset VerifiedAtUtc);
    private sealed record SignedIntent(Intent Data, string Mac);
    private sealed record SignedTerminal(Terminal Data, string Mac);

    public sealed class Delivery : IDisposable
    {
        private readonly FileStream? stream;
        private readonly IDisposable? guard;
        private readonly byte[] key;
        private readonly string intentMac;
        public LocalWriteResult? Previous { get; }
        internal Delivery(FileStream? stream, IDisposable? guard, LocalWriteResult? previous, byte[]? key = null, string intentMac = "") =>
            (this.stream, this.guard, Previous, this.key, this.intentMac) = (stream, guard, previous, key ?? [], intentMac);
        public LocalWriteResult Complete(LocalWriteResult result)
        {
            if (stream is null) throw new InvalidOperationException("No journal intent.");
            try
            {
                if (!ValidResult(result)) return new(Unknown, ErrorCodes.JournalUnavailable);
                var terminal = new Terminal(result.Status, result.ErrorCode, DateTimeOffset.UtcNow);
                var bytes = JsonSerializer.SerializeToUtf8Bytes(new SignedTerminal(terminal, TerminalMac(key, intentMac, terminal)), Options);
                stream.Write(bytes); stream.WriteByte((byte)'\n'); stream.Flush(true);
                return result;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return new(Unknown, ErrorCodes.JournalUnavailable); }
        }
        public void Dispose()
        {
            try { stream?.Dispose(); }
            finally { try { guard?.Dispose(); } finally { CryptographicOperations.ZeroMemory(key); } }
        }
    }

    public Delivery Begin(CapturePayload capture, DestinationProfile destination, int revision)
    {
        using var dataGuard = SafeVault.GuardDirectory(dataDirectory);
        string directory = Path.Combine(dataDirectory, "operations-v1");
        Directory.CreateDirectory(directory);
        IDisposable? guard = SafeVault.GuardDirectory(directory);
        FileStream? stream = null;
        byte[] key = [], input = [], digest = [];
        NamedLock? held = null;
        try
        {
            held = NamedLock.Acquire("Journal", directory, ErrorCodes.JournalBusy);
            key = ReadKey(directory);
            input = JsonSerializer.SerializeToUtf8Bytes(capture, Options);
            digest = HMACSHA256.HashData(key, input);
            string fingerprint = Convert.ToHexString(digest);
            string file = Path.Combine(directory, $"{capture.OperationId:N}.jsonl");
            // Compacted history is consulted before anything new is written. If it cannot be
            // verified, this operation may already exist, so the outcome is unknown, never new.
            Dictionary<Guid, byte[]>? compacted;
            try { compacted = LoadSegments(directory, key); }
            catch (BeamKeepException) { return new(null, null, new(Unknown, ErrorCodes.JournalUnavailable)); }
            byte[]? recorded = File.Exists(file) ? ReadFileBytes(file) ?? [] : null;
            byte[]? sealedRecord = compacted is not null && compacted.TryGetValue(capture.OperationId, out var found) ? found : null;
            if (recorded is not null || sealedRecord is not null)
            {
                if (recorded is not null && sealedRecord is not null && !recorded.AsSpan().SequenceEqual(sealedRecord))
                    return new(null, null, new(Unknown, ErrorCodes.JournalUnavailable));
                var prior = ReadRecord(recorded ?? sealedRecord!, capture.OperationId, key);
                if (prior.Intent is null) return new(null, null, new(Unknown, ErrorCodes.JournalUnavailable));
                bool same = CryptographicOperations.FixedTimeEquals(Convert.FromHexString(prior.Intent.Fingerprint), digest) &&
                    prior.Intent.DestinationId == destination.Id;
                return new(null, null, same ? prior.Result : new(Rejected, ErrorCodes.OperationIdReused));
            }
            string legacy = Path.Combine(dataDirectory, "append-operations");
            if (Directory.Exists(legacy))
            {
                using var legacyGuard = SafeVault.GuardDirectory(legacy);
                if (File.Exists(Path.Combine(legacy, $"{capture.OperationId:N}.reserved")))
                    return new(null, null, new(Unknown, ErrorCodes.OperationAlreadyExists));
            }
            // Quota check and reservation are serialized across native processes.
            int live = Directory.EnumerateFiles(directory, "*.jsonl").Take(MaximumOperations).Count();
            if (live >= MaximumOperations || live + (compacted?.Count ?? 0) >= MaximumCompactedOperations)
                throw new BeamKeepException(ErrorCodes.JournalFull);
            stream = SafeVault.OpenDataFile(file, create: true, write: true);
            var intent = new Intent(1, capture.OperationId, fingerprint, destination.Id, revision, destination.Mode, DateTimeOffset.UtcNow);
            string intentMac = Mac(key, JsonSerializer.SerializeToUtf8Bytes(intent, Options));
            stream.Write(JsonSerializer.SerializeToUtf8Bytes(new SignedIntent(intent, intentMac), Options));
            stream.WriteByte((byte)'\n'); stream.Flush(true);
            var delivery = new Delivery(stream, guard, null, key.ToArray(), intentMac);
            stream = null; guard = null;
            return delivery;
        }
        finally
        {
            stream?.Dispose(); guard?.Dispose();
            CryptographicOperations.ZeroMemory(key); CryptographicOperations.ZeroMemory(input); CryptographicOperations.ZeroMemory(digest);
            held?.Dispose();
        }
    }

    public LocalWriteResult Status(Guid operationId)
    {
        byte[] key = [];
        try
        {
            using var dataGuard = SafeVault.GuardDirectory(dataDirectory);
            string directory = Path.Combine(dataDirectory, "operations-v1");
            if (!Directory.Exists(directory)) return new(Unknown, ErrorCodes.OperationNotFound);
            using var guard = SafeVault.GuardDirectory(directory);
            string file = Path.Combine(directory, $"{operationId:N}.jsonl");
            bool live = File.Exists(file);
            if (!live && !Directory.Exists(Path.Combine(directory, SegmentsDirectory))) return new(Unknown, ErrorCodes.OperationNotFound);
            // Status is read-only, including when the key is missing.
            if (!File.Exists(Path.Combine(directory, "key.dpapi"))) return new(Unknown, ErrorCodes.JournalUnavailable);
            key = ReadKey(directory, create: false);
            var compacted = LoadSegments(directory, key);
            byte[]? sealedRecord = compacted is not null && compacted.TryGetValue(operationId, out var found) ? found : null;
            if (live)
            {
                var recorded = ReadFileBytes(file);
                if (recorded is null || sealedRecord is not null && !recorded.AsSpan().SequenceEqual(sealedRecord)) return new(Unknown, ErrorCodes.JournalUnavailable);
                return ReadRecord(recorded, operationId, key).Result;
            }
            return sealedRecord is null ? new(Unknown, ErrorCodes.OperationNotFound) : ReadRecord(sealedRecord, operationId, key).Result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BeamKeepException or ArgumentException or CryptographicException)
        { return new(Unknown, ErrorCodes.JournalUnavailable); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    // Null when the record cannot be read or has an impossible size; callers report unknown.
    private static byte[]? ReadFileBytes(string file)
    {
        try
        {
            using var stream = SafeVault.OpenDataFile(file, create: false, write: false);
            if (stream.Length is <= 0 or > MaximumRecordBytes) return null;
            byte[] bytes = new byte[(int)stream.Length]; stream.ReadExactly(bytes);
            return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BeamKeepException or ArgumentException) { return null; }
    }

    private static (Intent? Intent, LocalWriteResult Result) ReadRecord(byte[] bytes, Guid operationId, byte[] key)
    {
        try
        {
            if (bytes.Length is <= 0 or > MaximumRecordBytes) return (null, new(Unknown, ErrorCodes.JournalUnavailable));
            string text = new UTF8Encoding(false, true).GetString(bytes);
            var lines = text.Split('\n');
            if (lines.Length < 2 || lines.Length > 3 || lines[^1] != "") return (null, new(Unknown, ErrorCodes.JournalUnavailable));
            var signed = Parse<SignedIntent>(lines[0]);
            var intent = signed.Data;
            if (!TagMatches(signed.Mac, Mac(key, JsonSerializer.SerializeToUtf8Bytes(intent, Options))))
                return (null, new(Unknown, ErrorCodes.JournalUnavailable));
            if (intent.JournalVersion != 1 || intent.OperationId != operationId || intent.Fingerprint.Length != 64 ||
                !intent.Fingerprint.All(Uri.IsHexDigit) || string.IsNullOrWhiteSpace(intent.DestinationId) || intent.DestinationId.Length > Limits.MaxDestinationIdChars ||
                intent.ConfigRevision < 1 || !WriteModes.Supports(intent.Mode) || intent.StartedAtUtc == default)
                return (null, new(Unknown, ErrorCodes.JournalUnavailable));
            if (lines.Length == 2) return (intent, new(Unknown, ErrorCodes.OperationInterrupted));
            var signedTerminal = Parse<SignedTerminal>(lines[1]);
            var terminal = signedTerminal.Data;
            if (!TagMatches(signedTerminal.Mac, TerminalMac(key, signed.Mac, terminal)))
                return (null, new(Unknown, ErrorCodes.JournalUnavailable));
            var result = new LocalWriteResult(terminal.Status, terminal.ErrorCode);
            return ValidResult(result) && terminal.VerifiedAtUtc >= intent.StartedAtUtc
                ? (intent, result) : (null, new(Unknown, ErrorCodes.JournalUnavailable));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or BeamKeepException or ArgumentException or NullReferenceException)
        { return (null, new(Unknown, ErrorCodes.JournalUnavailable)); }
    }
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

    private static T Parse<T>(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 4 });
        StrictJson.CheckDuplicates(document.RootElement);
        return document.RootElement.Deserialize<T>(Options) ?? throw new JsonException("Invalid journal.");
    }
    private static bool ValidResult(LocalWriteResult result) => result.Status is Confirmed or Rejected or Partial or Unknown &&
        (result.Status != Confirmed || result.ErrorCode is null) &&
        (result.ErrorCode is null || result.ErrorCode.Length is > 0 and <= Limits.MaxErrorCodeChars && result.ErrorCode.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9' or '_'));

    private static string Mac(byte[] key, byte[] data) => Convert.ToHexString(HMACSHA256.HashData(key, data));
    private static string TerminalMac(byte[] key, string intentMac, Terminal terminal) =>
        Mac(key, Encoding.UTF8.GetBytes("beamkeep-terminal-v1\n" + intentMac + "\n" + JsonSerializer.Serialize(terminal, Options)));
    private static bool TagMatches(string? actual, string expected) => actual is { Length: 64 } && actual.All(Uri.IsHexDigit) &&
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(actual), Convert.FromHexString(expected));
    private static byte[] ReadKey(string directory, bool create = true)
    {
        string file = Path.Combine(directory, "key.dpapi");
        if (!File.Exists(file))
        {
            if (!create) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
            // Never regenerate a missing key for a nonempty journal, live or compacted.
            string segments = Path.Combine(directory, SegmentsDirectory);
            if (Directory.EnumerateFiles(directory, "*.jsonl").Any() || Directory.Exists(segments) && Directory.EnumerateFileSystemEntries(segments).Any())
                throw new BeamKeepException(ErrorCodes.JournalUnavailable);
            byte[] fresh = RandomNumberGenerator.GetBytes(32);
            try
            {
                byte[] protectedBytes = JournalKey.Transform(fresh, protect: true);
                using var stream = SafeVault.OpenDataFile(file, create: true, write: true);
                stream.Write(protectedBytes); stream.Flush(true);
            }
            finally { CryptographicOperations.ZeroMemory(fresh); }
        }
        using var keyStream = SafeVault.OpenDataFile(file, create: false, write: false);
        if (keyStream.Length is <= 0 or > 4096) throw new BeamKeepException(ErrorCodes.JournalUnavailable);
        byte[] protectedKey = new byte[(int)keyStream.Length]; keyStream.ReadExactly(protectedKey);
        byte[] key = JournalKey.Transform(protectedKey, protect: false);
        if (key.Length == 32) return key;
        CryptographicOperations.ZeroMemory(key);
        throw new BeamKeepException(ErrorCodes.JournalUnavailable);
    }
}
