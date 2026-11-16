using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed partial class OperationJournal
{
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
