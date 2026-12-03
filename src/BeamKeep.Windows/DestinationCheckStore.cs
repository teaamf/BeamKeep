using System.Diagnostics;
using System.Text.Json;
using BeamKeep.Core;

namespace BeamKeep.Windows;

public sealed record DestinationCheckRecord(DateTimeOffset CheckedAtUtc, string Message, bool Problem);

// Persists destination check timestamps beside configuration.json without altering
// configuration schema v1, revisions, or undo snapshots.
public sealed class DestinationCheckStore(string dataDirectory)
{
    private const int MaximumChecksBytes = 262_144;
    public string FilePath => Path.Combine(Path.GetFullPath(dataDirectory).TrimEnd('\\'), "destination-checks.json");

    public Dictionary<string, DestinationCheckRecord> Load()
    {
        long started = Stopwatch.GetTimestamp();
        try
        {
            string fullDir = Path.GetFullPath(dataDirectory).TrimEnd('\\');
            if (!Directory.Exists(@"\\?\" + fullDir)) return [];
            using var guard = SafeVault.GuardDirectory(fullDir);
            string path = Path.Combine(fullDir, "destination-checks.json");
            if (!File.Exists(@"\\?\" + path)) return [];
            using var stream = SafeVault.OpenDataFile(path, create: false, write: false);
            if (stream.Length is <= 0 or > MaximumChecksBytes) return [];
            using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { MaxDepth = 8 });
            var parsed = doc.RootElement.Deserialize<Dictionary<string, DestinationCheckRecord>>(ConfigurationStore.JsonOptions);
            return parsed ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or BeamKeepException or ArgumentException)
        {
            DiagnosticLog.Record(dataDirectory, "app", "checks.load-failed", durationMs: ElapsedMs(started), detailCode: ex is BeamKeepException bk ? bk.Code : ErrorCodes.InvalidConfiguration);
            return [];
        }
    }

    public void Record(string destinationId, string message, bool problem, DateTimeOffset? checkedAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(destinationId)) return;
        SafeVault.ValidateDataDirectory(dataDirectory);
        string fullDir = Path.GetFullPath(dataDirectory).TrimEnd('\\');
        if (!Directory.Exists(@"\\?\" + fullDir))
        {
            var parent = Path.GetDirectoryName(fullDir) ?? throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
            using var parentGuard = SafeVault.GuardDirectory(parent);
            Directory.CreateDirectory(@"\\?\" + fullDir);
        }
        using var guard = SafeVault.GuardDirectory(fullDir);
        string path = Path.Combine(fullDir, "destination-checks.json");
        using var held = NamedLock.Acquire("DestinationChecks", path, ErrorCodes.ConfigurationBusy);
        var current = Load();
        current[destinationId] = new(checkedAtUtc ?? DateTimeOffset.UtcNow, message, problem);
        WriteAtomic(path, current);
    }

    public void Remove(string destinationId)
    {
        if (string.IsNullOrWhiteSpace(destinationId)) return;
        long started = Stopwatch.GetTimestamp();
        try
        {
            string fullDir = Path.GetFullPath(dataDirectory).TrimEnd('\\');
            if (!Directory.Exists(@"\\?\" + fullDir)) return;
            using var guard = SafeVault.GuardDirectory(fullDir);
            string path = Path.Combine(fullDir, "destination-checks.json");
            if (!File.Exists(@"\\?\" + path)) return;
            using var held = NamedLock.Acquire("DestinationChecks", path, ErrorCodes.ConfigurationBusy);
            var current = Load();
            if (!current.Remove(destinationId)) return;
            WriteAtomic(path, current);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BeamKeepException or JsonException)
        {
            DiagnosticLog.Record(dataDirectory, "app", "checks.remove-failed", durationMs: ElapsedMs(started), detailCode: ex is BeamKeepException bk ? bk.Code : null);
        }
    }

    private static int ElapsedMs(long startedTimestamp) =>
        (int)Math.Clamp(Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds, 0d, int.MaxValue);

    private static void WriteAtomic(string path, Dictionary<string, DestinationCheckRecord> map)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(map, ConfigurationStore.JsonOptions);
        if (bytes.Length > MaximumChecksBytes) throw new BeamKeepException(ErrorCodes.ConfigurationTooLarge);
        string tmp = Path.Combine(Path.GetDirectoryName(path)!, $"checks-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = SafeVault.OpenDataFile(tmp, create: true, write: true))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            if (File.Exists(@"\\?\" + path))
                File.Replace(@"\\?\" + tmp, @"\\?\" + path, null);
            else
                File.Move(@"\\?\" + tmp, @"\\?\" + path, false);
        }
        finally
        {
            if (File.Exists(@"\\?\" + tmp)) File.Delete(@"\\?\" + tmp);
        }
    }
}
