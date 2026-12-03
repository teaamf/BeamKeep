using System.Text.Json;
using System.Text.Json.Serialization;
using BeamKeep.Core;

namespace BeamKeep.Windows;

public sealed record DestinationLocation(string DestinationId, string RootPath, string Folder, string RootIdentity, string FolderIdentity, string? NoteFileName = null);
public sealed record WindowsConfiguration(AppConfiguration Routing, IReadOnlyList<DestinationLocation> Locations);
public sealed record PreviousConfigurationSummary(bool Exists, bool Valid, int Revision, int DestinationCount, int RuleCount);

public sealed class ConfigurationStore
{
    public const int MaximumConfigurationBytes = 1_048_576;
    public string DataDirectory { get; }
    public string ConfigurationPath => Path.Combine(DataDirectory, "configuration.json");
    public string PreviousConfigurationPath => ConfigurationPath + ".previous";
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 16,
        WriteIndented = true
    };

    public ConfigurationStore(string? dataDirectory = null) => DataDirectory = dataDirectory ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeamKeep");

    private static string ExtendedPath(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) return path;
        string full = Path.GetFullPath(path);
        return full.Length >= 3 && full[1] == ':' && full[2] == '\\' ? @"\\?\" + full : full;
    }

    public WindowsConfiguration Load()
    {
        string extConfigPath = ExtendedPath(ConfigurationPath);
        if (!File.Exists(extConfigPath)) throw new BeamKeepException(ErrorCodes.SetupRequired);
        using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
        return LoadValidatedFromPath(ConfigurationPath);
    }

    private static WindowsConfiguration LoadValidatedFromPath(string filePath)
    {
        try
        {
            using var stream = SafeVault.OpenDataFile(filePath, create: false, write: false);
            if (stream.Length <= 0 || stream.Length > MaximumConfigurationBytes)
                throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
            using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { MaxDepth = 16 });
            StrictJson.CheckDuplicates(document.RootElement);
            var configuration = document.RootElement.Deserialize<WindowsConfiguration>(JsonOptions)
                ?? throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
            Validate(configuration);
            return configuration;
        }
        catch (JsonException)
        {
            throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        }
    }

    public PreviousConfigurationSummary InspectPrevious()
    {
        string extPrev = ExtendedPath(PreviousConfigurationPath);
        if (!File.Exists(extPrev)) return new(false, false, 0, 0, 0);
        try
        {
            using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
            var prev = LoadValidatedFromPath(PreviousConfigurationPath);
            return new(true, true, prev.Routing.Revision, prev.Routing.Destinations.Count, prev.Routing.Rules.Count);
        }
        catch (Exception ex) when (ex is BeamKeepException or IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new(true, false, 0, 0, 0);
        }
    }

    public string? ArchiveUnreadableToCorrupt()
    {
        using var held = NamedLock.Acquire("Configuration", ConfigurationPath, ErrorCodes.ConfigurationBusy);
        return ArchiveCurrentUnsafeToCorruptCore();
    }

    public (WindowsConfiguration Restored, string? ArchivedCorruptFileName) RestorePrevious()
    {
        using var held = NamedLock.Acquire("Configuration", ConfigurationPath, ErrorCodes.ConfigurationBusy);
        string extPrev = ExtendedPath(PreviousConfigurationPath);
        if (!File.Exists(extPrev)) throw new BeamKeepException(ErrorCodes.SetupRequired);
        using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
        var previous = LoadValidatedFromPath(PreviousConfigurationPath);
        int nextRevision = previous.Routing.Revision;
        string? archivedName = null;
        string extConfig = ExtendedPath(ConfigurationPath);
        if (File.Exists(extConfig))
        {
            try
            {
                var current = LoadValidatedFromPath(ConfigurationPath);
                nextRevision = Math.Max(nextRevision, current.Routing.Revision);
            }
            catch (BeamKeepException)
            {
                archivedName = ArchiveCurrentUnsafeToCorruptCore();
            }
        }
        var restored = previous with { Routing = previous.Routing with { Revision = checked(nextRevision + 1) } };
        var serialized = JsonSerializer.SerializeToUtf8Bytes(restored, JsonOptions);
        if (serialized.Length > MaximumConfigurationBytes) throw new BeamKeepException(ErrorCodes.ConfigurationTooLarge);
        SaveBytes(serialized);
        return (restored, archivedName);
    }

    private string? ArchiveCurrentUnsafeToCorruptCore()
    {
        string extConfig = ExtendedPath(ConfigurationPath);
        if (!File.Exists(extConfig)) return null;
        using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
        if ((File.GetAttributes(extConfig) & FileAttributes.ReparsePoint) != 0)
            throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        string archiveName = $"configuration.json.corrupt-{DateTimeOffset.UtcNow:yyyyMMddTHHmmssZ}-{Guid.NewGuid().ToString("N")[..8]}";
        string archivePath = Path.Combine(DataDirectory, archiveName);
        File.Move(extConfig, ExtendedPath(archivePath), false);
        return archiveName;
    }

    public void Save(WindowsConfiguration configuration, int? expectedRevision = null)
    {
        Validate(configuration);
        var serialized = JsonSerializer.SerializeToUtf8Bytes(configuration, JsonOptions);
        if (serialized.Length > MaximumConfigurationBytes) throw new BeamKeepException(ErrorCodes.ConfigurationTooLarge);
        // Serialize writers across processes, then compare the settings the editor actually read.
        using var held = NamedLock.Acquire("Configuration", ConfigurationPath, ErrorCodes.ConfigurationBusy);
        if (expectedRevision is { } expected)
        {
            int current = File.Exists(ExtendedPath(ConfigurationPath)) ? Load().Routing.Revision : 0;
            if (expected < 0 || current != expected || configuration.Routing.Revision <= current)
                throw new BeamKeepException(ErrorCodes.ConfigurationChanged);
        }
        SaveBytes(serialized);
    }

    private void SaveBytes(byte[] serialized)
    {
        SafeVault.ValidateDataDirectory(DataDirectory);
        Directory.CreateDirectory(ExtendedPath(DataDirectory));
        using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
        string extConfig = ExtendedPath(ConfigurationPath);
        string extPrev = ExtendedPath(PreviousConfigurationPath);
        if (File.Exists(extConfig) && (File.GetAttributes(extConfig) & FileAttributes.ReparsePoint) != 0)
            throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        var temporary = Path.Combine(DataDirectory, $"config-{Guid.NewGuid():N}.tmp");
        string extTemp = ExtendedPath(temporary);
        try
        {
            using (var stream = SafeVault.OpenDataFile(temporary, create: true, write: true))
            {
                stream.Write(serialized);
                stream.Flush(true);
            }
            if (File.Exists(extConfig)) File.Replace(extTemp, extConfig, extPrev);
            else File.Move(extTemp, extConfig, false);

            // Verify written configuration on disk before confirming save (MolliKey GenerationStore pattern).
            using (var readBack = SafeVault.OpenDataFile(ConfigurationPath, create: false, write: false))
            {
                if (readBack.Length != serialized.Length)
                    throw new BeamKeepException(ErrorCodes.WriteVerificationFailed);
            }
            _ = LoadValidatedFromPath(ConfigurationPath);
        }
        finally { if (File.Exists(extTemp)) File.Delete(extTemp); }
    }

    public static void Validate(WindowsConfiguration configuration)
    {
        if (configuration.Routing is null || configuration.Locations is null ||
            configuration.Routing.SchemaVersion != 1 || configuration.Routing.Revision < 1 ||
            configuration.Routing.Destinations is null || configuration.Routing.Rules is null ||
            configuration.Routing.Destinations.Count > Limits.MaxDestinations || configuration.Routing.Rules.Count > Limits.MaxRules ||
            configuration.Locations.Count != configuration.Routing.Destinations.Count)
            throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var destination in configuration.Routing.Destinations)
        {
            if (destination is null || string.IsNullOrWhiteSpace(destination.Id) || destination.Id.Length > Limits.MaxDestinationIdChars ||
                string.IsNullOrWhiteSpace(destination.Label) || destination.Label.Length > Limits.MaxDestinationLabelChars ||
                !ids.Add(destination.Id) || !LocalMarkdownAdapter.Supports(destination.AdapterId) ||
                !WriteModes.Supports(destination.Mode)) throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
            var locations = configuration.Locations.Where(x => x is not null && x.DestinationId == destination.Id).ToArray();
            if (locations.Length != 1 || string.IsNullOrWhiteSpace(locations[0].RootPath) ||
                string.IsNullOrWhiteSpace(locations[0].RootIdentity) || string.IsNullOrWhiteSpace(locations[0].FolderIdentity) || locations[0].Folder is null)
                throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
            if (destination.Mode == WriteModes.ExistingNote ? !SafeVault.ValidNoteFileName(locations[0].NoteFileName) : locations[0].NoteFileName is not null)
                throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        }
        if (configuration.Routing.DefaultDestinationId is { } defaultId && !ids.Contains(defaultId))
            throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        var ruleIds = new HashSet<string>(StringComparer.Ordinal);
        var predicates = new HashSet<(string Host, bool IncludeSubdomains)>();
        foreach (var rule in configuration.Routing.Rules)
            if (rule is null || string.IsNullOrWhiteSpace(rule.Id) || !ruleIds.Add(rule.Id) ||
                !ids.Contains(rule.DestinationId) || !RoutingEngine.TryCanonicalizeHost(rule.Host, out var canonicalHost) ||
                !predicates.Add((canonicalHost, rule.IncludeSubdomains)))
                throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
    }
}

public sealed class BeamKeepException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public static class StrictJson
{
    public static void CheckDuplicates(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new JsonException("Duplicate member.");
                CheckDuplicates(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) CheckDuplicates(item);
    }
}
