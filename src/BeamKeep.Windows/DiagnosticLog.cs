using System.Globalization;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;

namespace BeamKeep.Windows;

public sealed record DiagnosticEntry(
    DateTimeOffset TimestampUtc,
    string Component,
    string EventCode,
    int DurationMs,
    string? CorrelationId,
    string? DetailCode,
    string AppVersion);

// Privacy-safe allowlist diagnostics (D14): records only bounded codes, durations,
// correlation UUIDs, and app versions. Strictly omits passage text, URLs, titles, and paths.
public static class DiagnosticLog
{
    public const int MaximumFileBytes = 524_288;
    public const int MaximumEntries = 1_500;
    private static readonly string AppVersionString = typeof(DiagnosticLog).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

    public static string FilePath(string dataDirectory) =>
        Path.Combine(Path.GetFullPath(dataDirectory).TrimEnd('\\'), "diagnostics-v1.jsonl");

    private static readonly HashSet<string> AllowedComponents = new(StringComparer.Ordinal)
    {
        "app", "host", "windows"
    };

    private static readonly HashSet<string> AllowedEvents = new(StringComparer.Ordinal)
    {
        "host.unhandled-error",
        "checks.load-failed",
        "checks.save-failed",
        "checks.remove-failed",
        "settings.reload-failed",
        "settings.save-failed",
        "settings.undo-failed",
        "browser.check-failed",
        "settings.previous-restored",
        "settings.previous-restore-failed",
        "settings.corrupt-archived",
        "settings.corrupt-archive-failed",
        "clipboard.busy",
        "destination.auth-failed",
        "destination.test-delete-failed",
        "capture.quick-failed",
        "capture.test-failed",
        "unknown.event"
    };

    private static readonly HashSet<string> AllowedDetailCodes = new(ErrorCodes.All, StringComparer.Ordinal);

    public static void Record(
        string? dataDirectory,
        string component,
        string eventCode,
        int durationMs = 0,
        string? correlationId = null,
        string? detailCode = null)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory)) return;
        try
        {
            SafeVault.ValidateDataDirectory(dataDirectory);
            string fullDir = Path.GetFullPath(dataDirectory).TrimEnd('\\');
            Directory.CreateDirectory(@"\\?\" + fullDir);
            using var guard = SafeVault.GuardDirectory(fullDir);
            string path = Path.Combine(fullDir, "diagnostics-v1.jsonl");
            using var held = NamedLock.Acquire("Diagnostics", path, ErrorCodes.ConfigurationBusy);

            var entry = new DiagnosticEntry(
                DateTimeOffset.UtcNow,
                AllowlistedComponent(component),
                AllowlistedEvent(eventCode),
                Math.Max(0, durationMs),
                SanitizeCorrelationId(correlationId),
                AllowlistedDetailCode(detailCode),
                AppVersionString);

            byte[] line = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(entry, CompactJsonOptions) + "\n");
            if (File.Exists(@"\\?\" + path))
            {
                long existingLen = new FileInfo(@"\\?\" + path).Length;
                if (existingLen + line.Length > MaximumFileBytes)
                    TrimExisting(path, line);
                else
                {
                    using var stream = SafeVault.OpenDataFile(path, create: false, write: true);
                    stream.Seek(0, SeekOrigin.End);
                    stream.Write(line);
                    stream.Flush(true);
                }
            }
            else
            {
                using var stream = SafeVault.OpenDataFile(path, create: true, write: true);
                stream.Write(line);
                stream.Flush(true);
            }
        }
        catch
        {
            // Diagnostics are strictly best-effort and must never fail user operations.
        }
    }

    public static IReadOnlyList<DiagnosticEntry> ReadRecent(string dataDirectory, int maxEntries = 20)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory) || maxEntries <= 0) return [];
        try
        {
            string fullDir = Path.GetFullPath(dataDirectory).TrimEnd('\\');
            if (!Directory.Exists(@"\\?\" + fullDir)) return [];
            using var guard = SafeVault.GuardDirectory(fullDir);
            string path = Path.Combine(fullDir, "diagnostics-v1.jsonl");
            if (!File.Exists(@"\\?\" + path)) return [];
            using var stream = SafeVault.OpenDataFile(path, create: false, write: false);
            if (stream.Length <= 0 || stream.Length > MaximumFileBytes * 2) return [];
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var list = new List<DiagnosticEntry>();
            while (reader.ReadLine() is { } raw)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                try
                {
                    var item = JsonSerializer.Deserialize<DiagnosticEntry>(raw, CompactJsonOptions);
                    if (item is not null)
                    {
                        list.Add(new DiagnosticEntry(
                            item.TimestampUtc,
                            AllowlistedComponent(item.Component),
                            AllowlistedEvent(item.EventCode),
                            Math.Max(0, item.DurationMs),
                            SanitizeCorrelationId(item.CorrelationId),
                            AllowlistedDetailCode(item.DetailCode),
                            SanitizeAppVersion(item.AppVersion)));
                    }
                }
                catch (JsonException) { }
            }
            return list.Count <= maxEntries ? list : list.Skip(list.Count - maxEntries).ToArray();
        }
        catch
        {
            return [];
        }
    }

    public static string BuildSanitizedSummary(
        string dataDirectory,
        WindowsConfiguration? config,
        string? loadError,
        BrowserReadinessReport? browserReport = null,
        int? journalRecordCount = null)
    {
        int liveRecords = journalRecordCount ?? CountJournalFiles(dataDirectory);
        var sb = new StringBuilder();
        sb.AppendLine($"BeamKeep diagnostic summary (privacy-safe allowlist, v{AppVersionString})");
        sb.AppendLine($"GeneratedUtc: {DateTimeOffset.UtcNow:O}");
        sb.AppendLine($"SettingsState: {(loadError is null ? "readable" : AllowlistedDetailCode(loadError) ?? ErrorCodes.ConfigurationUnreadable)}");
        if (config is not null)
            sb.AppendLine($"Configuration: schema={config.Routing.SchemaVersion}, revision={config.Routing.Revision}, places={config.Routing.Destinations.Count}, rules={config.Routing.Rules.Count}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"JournalRecords: {liveRecords} / {OperationJournal.MaximumOperations}");
        int warningThreshold = (OperationJournal.MaximumOperations * 4) / 5;
        if (liveRecords >= OperationJournal.MaximumOperations)
            sb.AppendLine(CultureInfo.InvariantCulture, $"JournalWarning: full (100% of {OperationJournal.MaximumOperations} live journal limit reached; new captures are refused).");
        else if (liveRecords >= warningThreshold)
            sb.AppendLine(CultureInfo.InvariantCulture, $"JournalWarning: approaching ceiling ({liveRecords} / {OperationJournal.MaximumOperations}, >= 80%).");
        if (browserReport is not null)
        {
            sb.AppendLine($"BrowserReadiness: Chrome={(browserReport.Chrome.Ready ? "ready" : "not-ready")}, Edge={(browserReport.Edge.Ready ? "ready" : "not-ready")}");
        }
        var recent = ReadRecent(dataDirectory, 10);
        if (recent.Count > 0)
        {
            sb.AppendLine("RecentEvents:");
            foreach (var e in recent)
            {
                string? detail = AllowlistedDetailCode(e.DetailCode);
                string? corr = SanitizeCorrelationId(e.CorrelationId);
                sb.AppendLine(CultureInfo.InvariantCulture, $"  - {e.TimestampUtc:O} [{AllowlistedComponent(e.Component)}] {AllowlistedEvent(e.EventCode)}{(detail is not null ? $" ({detail})" : "")} {Math.Max(0, e.DurationMs)}ms{(corr is not null ? $" id={corr}" : "")}");
            }
        }
        else
        {
            sb.AppendLine("RecentEvents: none");
        }
        return sb.ToString().TrimEnd();
    }

    private static int CountJournalFiles(string dataDirectory)
    {
        try
        {
            string journalDir = Path.Combine(Path.GetFullPath(dataDirectory).TrimEnd('\\'), "operations-v1");
            if (!Directory.Exists(@"\\?\" + journalDir)) return 0;
            return Directory.EnumerateFiles(@"\\?\" + journalDir, "*.jsonl").Count();
        }
        catch { return 0; }
    }

    private static void TrimExisting(string path, byte[] nextLine)
    {
        var existing = new List<byte[]>();
        using (var stream = SafeVault.OpenDataFile(path, create: false, write: false))
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        {
            while (reader.ReadLine() is { } line)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    existing.Add(Encoding.UTF8.GetBytes(line + "\n"));
            }
        }
        int keepFrom = Math.Max(0, existing.Count - (MaximumEntries / 2));
        var retained = existing.Skip(keepFrom).ToList();
        retained.Add(nextLine);

        string tmp = path + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = SafeVault.OpenDataFile(tmp, create: true, write: true))
            {
                foreach (var item in retained) stream.Write(item);
                stream.Flush(true);
            }
            File.Replace(@"\\?\" + tmp, @"\\?\" + path, null);
        }
        finally
        {
            if (File.Exists(@"\\?\" + tmp)) File.Delete(@"\\?\" + tmp);
        }
    }

    internal static string AllowlistedComponent(string? value) =>
        value is not null && AllowedComponents.Contains(value) ? value : "unknown";

    internal static string AllowlistedEvent(string? value) =>
        value is not null && AllowedEvents.Contains(value) ? value : "unknown.event";

    internal static string? AllowlistedDetailCode(string? value) =>
        value is not null && AllowedDetailCodes.Contains(value) ? value : null;

    internal static string? SanitizeCorrelationId(string? value) =>
        Guid.TryParse(value, out var parsed) && parsed != Guid.Empty ? parsed.ToString("N") : null;

    internal static string SanitizeAppVersion(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 32) return "unknown";
        foreach (char c in value)
        {
            if (!((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c is '.' or '+' or '-'))
                return "unknown";
        }
        return value;
    }

    private static readonly JsonSerializerOptions CompactJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
}
