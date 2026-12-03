using System.Text.Json;
using BeamKeep.Windows;

// Origins are browser allowlists, not protection from malware already running as this user.
if (args.Length is < 1 or > 3) return 2;
bool hasParentWindow = false;
string? dataDirArg = null;
for (int i = 1; i < args.Length; i++)
{
    if (!hasParentWindow && args[i].StartsWith("--parent-window=", StringComparison.Ordinal) &&
        ulong.TryParse(args[i][16..], out _))
    {
        hasParentWindow = true;
    }
    else if (dataDirArg is null && args[i].StartsWith("--data-dir=", StringComparison.Ordinal))
    {
        dataDirArg = args[i][11..];
    }
    else return 2;
}
string? dataDir = null;
try
{
    var path = Path.Combine(AppContext.BaseDirectory, "allowed-origins.json");
    if (!File.Exists(path)) return 2;
    var origins = JsonSerializer.Deserialize<string[]>(File.ReadAllBytes(path));
    if (origins is null || !origins.Contains(args[0], StringComparer.Ordinal)) return 2;
    dataDir = dataDirArg ?? Environment.GetEnvironmentVariable("BEAMKEEP_DATA_DIR");
    if (dataDir is not null)
    {
        try { SafeVault.ValidateDataDirectory(dataDir); }
        catch (Exception) { return 2; }
    }
    using var input = Console.OpenStandardInput();
    using var output = Console.OpenStandardOutput();
    await new NativeSession(new ConfigurationStore(dataDir)).RunAsync(input, output);
    return 0;
}
catch (Exception ex)
{
    // Raw exception messages can contain paths or capture data; never emit them.
    var effectiveDataDir = dataDir ?? new ConfigurationStore().DataDirectory;
    DiagnosticLog.Record(effectiveDataDir, "host", "host.unhandled-error", detailCode: ex is BeamKeepException bk ? bk.Code : null);
    return 1;
}
