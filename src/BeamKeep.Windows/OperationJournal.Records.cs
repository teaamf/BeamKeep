using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed partial class OperationJournal
{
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
}
