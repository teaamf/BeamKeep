using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using System.Text;
using BeamKeep.Core;

namespace BeamKeep.Windows;

public sealed record DestinationLocation(string DestinationId, string RootPath, string Folder, string RootIdentity, string FolderIdentity, string? NoteFileName = null);
public sealed record WindowsConfiguration(AppConfiguration Routing, IReadOnlyList<DestinationLocation> Locations);

public sealed class ConfigurationStore
{
    public const int MaximumConfigurationBytes = 1_048_576;
    public string DataDirectory { get; }
    public string ConfigurationPath => Path.Combine(DataDirectory, "configuration.json");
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

    public WindowsConfiguration Load()
    {
        if (!File.Exists(ConfigurationPath)) throw new BeamKeepException("SETUP_REQUIRED");
        using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
        if ((File.GetAttributes(ConfigurationPath) & FileAttributes.ReparsePoint) != 0)
            throw new BeamKeepException("INVALID_CONFIGURATION");
        using var stream = new FileStream(ConfigurationPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > MaximumConfigurationBytes) throw new BeamKeepException("INVALID_CONFIGURATION");
        using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { MaxDepth = 16 });
        StrictJson.CheckDuplicates(document.RootElement);
        var configuration = document.RootElement.Deserialize<WindowsConfiguration>(JsonOptions)
            ?? throw new BeamKeepException("INVALID_CONFIGURATION");
        Validate(configuration);
        return configuration;
    }

    public void Save(WindowsConfiguration configuration, int? expectedRevision = null)
    {
        Validate(configuration);
        var serialized = JsonSerializer.SerializeToUtf8Bytes(configuration, JsonOptions);
        if (serialized.Length > MaximumConfigurationBytes) throw new BeamKeepException("CONFIGURATION_TOO_LARGE");
        // Serialize writers across processes, then compare the settings the editor actually read.
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(ConfigurationPath).ToUpperInvariant())));
        using var mutex = new Mutex(false, @"Local\BeamKeep.Configuration." + key);
        bool acquired = false;
        try
        {
            try { acquired = mutex.WaitOne(TimeSpan.FromSeconds(5)); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new BeamKeepException("CONFIGURATION_BUSY");
            if (expectedRevision is { } expected)
            {
                int current = File.Exists(ConfigurationPath) ? Load().Routing.Revision : 0;
                if (expected < 0 || current != expected || configuration.Routing.Revision <= current)
                    throw new BeamKeepException("CONFIGURATION_CHANGED");
            }
            SaveBytes(serialized);
        }
        finally { if (acquired) mutex.ReleaseMutex(); }
    }

    private void SaveBytes(byte[] serialized)
    {
        var parent = Path.GetDirectoryName(Path.GetFullPath(DataDirectory)) ?? throw new BeamKeepException("INVALID_CONFIGURATION");
        using var parentGuard = SafeVault.GuardDirectory(parent);
        Directory.CreateDirectory(DataDirectory);
        using var directoryGuard = SafeVault.GuardDirectory(DataDirectory);
        if (File.Exists(ConfigurationPath) && (File.GetAttributes(ConfigurationPath) & FileAttributes.ReparsePoint) != 0)
            throw new BeamKeepException("INVALID_CONFIGURATION");
        var temporary = Path.Combine(DataDirectory, $"config-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(serialized);
                stream.Flush(true);
            }
            if (File.Exists(ConfigurationPath)) File.Replace(temporary, ConfigurationPath, ConfigurationPath + ".previous");
            else File.Move(temporary, ConfigurationPath, false);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public static void Validate(WindowsConfiguration configuration)
    {
        if (configuration.Routing is null || configuration.Locations is null ||
            configuration.Routing.SchemaVersion != 1 || configuration.Routing.Revision < 1 ||
            configuration.Routing.Destinations is null || configuration.Routing.Rules is null ||
            configuration.Routing.Destinations.Count > 100 || configuration.Routing.Rules.Count > 1000 ||
            configuration.Locations.Count != configuration.Routing.Destinations.Count)
            throw new BeamKeepException("INVALID_CONFIGURATION");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var destination in configuration.Routing.Destinations)
        {
            if (destination is null || string.IsNullOrWhiteSpace(destination.Id) || destination.Id.Length > 100 ||
                string.IsNullOrWhiteSpace(destination.Label) || destination.Label.Length > 200 ||
                !ids.Add(destination.Id) || !LocalMarkdownAdapter.Supports(destination.AdapterId) ||
                !WriteModes.Supports(destination.Mode)) throw new BeamKeepException("INVALID_CONFIGURATION");
            var locations = configuration.Locations.Where(x => x is not null && x.DestinationId == destination.Id).ToArray();
            if (locations.Length != 1 || string.IsNullOrWhiteSpace(locations[0].RootPath) ||
                string.IsNullOrWhiteSpace(locations[0].RootIdentity) || string.IsNullOrWhiteSpace(locations[0].FolderIdentity) || locations[0].Folder is null)
                throw new BeamKeepException("INVALID_CONFIGURATION");
            if (destination.Mode == WriteModes.ExistingNote ? !SafeVault.ValidNoteFileName(locations[0].NoteFileName) : locations[0].NoteFileName is not null)
                throw new BeamKeepException("INVALID_CONFIGURATION");
        }
        if (configuration.Routing.DefaultDestinationId is { } defaultId && !ids.Contains(defaultId))
            throw new BeamKeepException("INVALID_CONFIGURATION");
        var ruleIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in configuration.Routing.Rules)
            if (rule is null || string.IsNullOrWhiteSpace(rule.Id) || !ruleIds.Add(rule.Id) ||
                !ids.Contains(rule.DestinationId) || !RoutingEngine.ValidHost(rule.Host))
                throw new BeamKeepException("INVALID_CONFIGURATION");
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
