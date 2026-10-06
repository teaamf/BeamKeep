using System.Text.Json;
using BeamKeep.Windows;

// Origins are browser allowlists, not protection from malware already running as this user.
if (args.Length is < 1 or > 2 ||
    (args.Length == 2 && (!args[1].StartsWith("--parent-window=", StringComparison.Ordinal) ||
        !ulong.TryParse(args[1][16..], out _)))) return 2;
try
{
    var path = Path.Combine(AppContext.BaseDirectory, "allowed-origins.json");
    if (!File.Exists(path)) return 2;
    var origins = JsonSerializer.Deserialize<string[]>(File.ReadAllBytes(path));
    if (origins is null || !origins.Contains(args[0], StringComparer.Ordinal)) return 2;
    using var input = Console.OpenStandardInput();
    using var output = Console.OpenStandardOutput();
    await new NativeSession(new ConfigurationStore()).RunAsync(input, output);
    return 0;
}
catch (Exception)
{
    // Raw exception messages can contain paths or capture data; never emit them.
    return 1;
}
