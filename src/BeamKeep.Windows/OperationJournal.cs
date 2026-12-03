using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

// One immutable intent plus one appended terminal record. A torn terminal record
// resolves UNKNOWN. An intent is flushed before entering ANY destination adapter.
// Do not expire records: removing one removes cross-destination replay protection.
public sealed partial class OperationJournal(string dataDirectory)
{
    private readonly TimeSpan lockTimeout = TimeSpan.FromSeconds(12);
    internal OperationJournal(string dataDirectory, TimeSpan lockTimeout) : this(dataDirectory) => this.lockTimeout = lockTimeout;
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

    public Delivery Begin(CapturePayload capture, DestinationProfile destination, int revision) =>
        BeginCore(capture.OperationId, JsonSerializer.SerializeToUtf8Bytes(capture, Options), destination, revision);

    internal Delivery BeginDesktop(Guid operationId, string text, string title, DateTimeOffset capturedAt, DestinationProfile destination, int revision) =>
        BeginCore(operationId, JsonSerializer.SerializeToUtf8Bytes(new { Kind = "desktop-v1", OperationId = operationId, Text = text, Title = title, CapturedAt = capturedAt }, Options), destination, revision);

    private Delivery BeginCore(Guid operationId, byte[] input, DestinationProfile destination, int revision)
    {
        string directory = SafeVault.EnsureSubdirectory(dataDirectory, "operations-v1");
        IDisposable? guard = SafeVault.GuardDirectory(directory);
        FileStream? stream = null;
        byte[] key = [], digest = [];
        NamedLock? held = null;
        try
        {
            held = NamedLock.Acquire("Journal", directory, ErrorCodes.JournalBusy, lockTimeout);
            key = ReadKey(directory);
            digest = HMACSHA256.HashData(key, input);
            string fingerprint = Convert.ToHexString(digest);
            string file = Path.Combine(directory, $"{operationId:N}.jsonl");
            // Compacted history is consulted before anything new is written. If it cannot be
            // verified, this operation may already exist, so the outcome is unknown, never new.
            Dictionary<Guid, byte[]>? compacted;
            try { compacted = LoadSegments(directory, key); }
            catch (BeamKeepException) { return new(null, null, new(Unknown, ErrorCodes.JournalUnavailable)); }
            byte[]? recorded = File.Exists(file) ? ReadFileBytes(file) ?? [] : null;
            byte[]? sealedRecord = compacted is not null && compacted.TryGetValue(operationId, out var found) ? found : null;
            if (recorded is not null || sealedRecord is not null)
            {
                if (recorded is not null && sealedRecord is not null && !recorded.AsSpan().SequenceEqual(sealedRecord))
                    return new(null, null, new(Unknown, ErrorCodes.JournalUnavailable));
                var prior = ReadRecord(recorded ?? sealedRecord!, operationId, key);
                if (prior.Intent is null) return new(null, null, new(Unknown, ErrorCodes.JournalUnavailable));
                bool same = CryptographicOperations.FixedTimeEquals(Convert.FromHexString(prior.Intent.Fingerprint), digest) &&
                    prior.Intent.DestinationId == destination.Id;
                return new(null, null, same ? prior.Result : new(Rejected, ErrorCodes.OperationIdReused));
            }
            string legacy = Path.Combine(dataDirectory, "append-operations");
            if (Directory.Exists(legacy))
            {
                using var legacyGuard = SafeVault.GuardDirectory(legacy);
                if (File.Exists(Path.Combine(legacy, $"{operationId:N}.reserved")))
                    return new(null, null, new(Unknown, ErrorCodes.OperationAlreadyExists));
            }
            // Quota check and reservation are serialized across native processes.
            int live = Directory.EnumerateFiles(directory, "*.jsonl").Take(MaximumOperations).Count();
            if (live >= MaximumOperations || live + (compacted?.Count ?? 0) >= MaximumCompactedOperations)
                throw new BeamKeepException(ErrorCodes.JournalFull);
            stream = SafeVault.OpenDataFile(file, create: true, write: true);
            var intent = new Intent(1, operationId, fingerprint, destination.Id, revision, destination.Mode, DateTimeOffset.UtcNow);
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
}
