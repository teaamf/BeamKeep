using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;

namespace BeamKeep.Windows;

// One immutable intent plus one appended terminal record. A torn terminal record
// resolves UNKNOWN. An intent is flushed before entering ANY destination adapter.
// Do not expire records: removing one removes cross-destination replay protection.
public sealed class OperationJournal(string dataDirectory)
{
    public const int MaximumOperations = 50_000;
    public const int MaximumRecordBytes = 4096;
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
                if (!ValidResult(result)) return new("unknown", "JOURNAL_UNAVAILABLE");
                var terminal = new Terminal(result.Status, result.ErrorCode, DateTimeOffset.UtcNow);
                var bytes = JsonSerializer.SerializeToUtf8Bytes(new SignedTerminal(terminal, TerminalMac(key, intentMac, terminal)), Options);
                stream.Write(bytes); stream.WriteByte((byte)'\n'); stream.Flush(true);
                return result;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return new("unknown", "JOURNAL_UNAVAILABLE"); }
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
        var name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(directory).ToUpperInvariant())));
        using var mutex = new Mutex(false, @"Local\BeamKeep.Journal." + name);
        bool acquired = false;
        try
        {
            try { acquired = mutex.WaitOne(TimeSpan.FromSeconds(5)); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new BeamKeepException("JOURNAL_BUSY");
            key = ReadKey(directory);
            input = JsonSerializer.SerializeToUtf8Bytes(capture, Options);
            digest = HMACSHA256.HashData(key, input);
            string fingerprint = Convert.ToHexString(digest);
            string file = Path.Combine(directory, $"{capture.OperationId:N}.jsonl");
            if (File.Exists(file))
            {
                var prior = Read(file, capture.OperationId, key);
                if (prior.Intent is null) return new(null, null, new("unknown", "JOURNAL_UNAVAILABLE"));
                bool same = CryptographicOperations.FixedTimeEquals(Convert.FromHexString(prior.Intent.Fingerprint), digest) &&
                    prior.Intent.DestinationId == destination.Id;
                return new(null, null, same ? prior.Result : new("rejected", "OPERATION_ID_REUSED"));
            }
            string legacy = Path.Combine(dataDirectory, "append-operations");
            if (Directory.Exists(legacy))
            {
                using var legacyGuard = SafeVault.GuardDirectory(legacy);
                if (File.Exists(Path.Combine(legacy, $"{capture.OperationId:N}.reserved")))
                    return new(null, null, new("unknown", "OPERATION_ALREADY_EXISTS"));
            }
            // Quota check and reservation are serialized across native processes.
            if (Directory.EnumerateFiles(directory, "*.jsonl").Take(MaximumOperations).Count() >= MaximumOperations)
                throw new BeamKeepException("JOURNAL_FULL");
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
            if (acquired) mutex.ReleaseMutex();
        }
    }

    public LocalWriteResult Status(Guid operationId)
    {
        byte[] key = [];
        try
        {
            using var dataGuard = SafeVault.GuardDirectory(dataDirectory);
            string directory = Path.Combine(dataDirectory, "operations-v1");
            if (!Directory.Exists(directory)) return new("unknown", "OPERATION_NOT_FOUND");
            using var guard = SafeVault.GuardDirectory(directory);
            string file = Path.Combine(directory, $"{operationId:N}.jsonl");
            if (!File.Exists(file)) return new("unknown", "OPERATION_NOT_FOUND");
            // Status is read-only, including when the key is missing.
            if (!File.Exists(Path.Combine(directory, "key.dpapi"))) return new("unknown", "JOURNAL_UNAVAILABLE");
            key = ReadKey(directory, create: false);
            return Read(file, operationId, key).Result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BeamKeepException or ArgumentException or CryptographicException)
        { return new("unknown", "JOURNAL_UNAVAILABLE"); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    private static (Intent? Intent, LocalWriteResult Result) Read(string file, Guid operationId, byte[] key)
    {
        try
        {
            using var stream = SafeVault.OpenDataFile(file, create: false, write: false);
            if (stream.Length is <= 0 or > MaximumRecordBytes) return (null, new("unknown", "JOURNAL_UNAVAILABLE"));
            byte[] bytes = new byte[(int)stream.Length]; stream.ReadExactly(bytes);
            string text = new UTF8Encoding(false, true).GetString(bytes);
            var lines = text.Split('\n');
            if (lines.Length < 2 || lines.Length > 3 || lines[^1] != "") return (null, new("unknown", "JOURNAL_UNAVAILABLE"));
            var signed = Parse<SignedIntent>(lines[0]);
            var intent = signed.Data;
            if (!TagMatches(signed.Mac, Mac(key, JsonSerializer.SerializeToUtf8Bytes(intent, Options))))
                return (null, new("unknown", "JOURNAL_UNAVAILABLE"));
            if (intent.JournalVersion != 1 || intent.OperationId != operationId || intent.Fingerprint.Length != 64 ||
                !intent.Fingerprint.All(Uri.IsHexDigit) || string.IsNullOrWhiteSpace(intent.DestinationId) || intent.DestinationId.Length > 100 ||
                intent.ConfigRevision < 1 || !WriteModes.Supports(intent.Mode) || intent.StartedAtUtc == default)
                return (null, new("unknown", "JOURNAL_UNAVAILABLE"));
            if (lines.Length == 2) return (intent, new("unknown", "OPERATION_INTERRUPTED"));
            var signedTerminal = Parse<SignedTerminal>(lines[1]);
            var terminal = signedTerminal.Data;
            if (!TagMatches(signedTerminal.Mac, TerminalMac(key, signed.Mac, terminal)))
                return (null, new("unknown", "JOURNAL_UNAVAILABLE"));
            var result = new LocalWriteResult(terminal.Status, terminal.ErrorCode);
            return ValidResult(result) && terminal.VerifiedAtUtc >= intent.StartedAtUtc
                ? (intent, result) : (null, new("unknown", "JOURNAL_UNAVAILABLE"));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or BeamKeepException or ArgumentException or NullReferenceException)
        { return (null, new("unknown", "JOURNAL_UNAVAILABLE")); }
    }
    private static T Parse<T>(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 4 });
        StrictJson.CheckDuplicates(document.RootElement);
        return document.RootElement.Deserialize<T>(Options) ?? throw new JsonException("Invalid journal.");
    }
    private static bool ValidResult(LocalWriteResult result) => result.Status is "confirmed" or "rejected" or "partial" or "unknown" &&
        (result.Status != "confirmed" || result.ErrorCode is null) &&
        (result.ErrorCode is null || result.ErrorCode.Length is > 0 and <= 100 && result.ErrorCode.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9' or '_'));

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
            if (!create) throw new BeamKeepException("JOURNAL_UNAVAILABLE");
            // Never regenerate a missing key for a nonempty journal.
            if (Directory.EnumerateFiles(directory, "*.jsonl").Any()) throw new BeamKeepException("JOURNAL_UNAVAILABLE");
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
        if (keyStream.Length is <= 0 or > 4096) throw new BeamKeepException("JOURNAL_UNAVAILABLE");
        byte[] protectedKey = new byte[(int)keyStream.Length]; keyStream.ReadExactly(protectedKey);
        byte[] key = JournalKey.Transform(protectedKey, protect: false);
        if (key.Length == 32) return key;
        CryptographicOperations.ZeroMemory(key);
        throw new BeamKeepException("JOURNAL_UNAVAILABLE");
    }
}
