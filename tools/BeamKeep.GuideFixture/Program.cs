using System.Text.Json;
using BeamKeep.Core;
using BeamKeep.Windows;

// Reproducible synthetic documentation fixture. Settings are restored with a
// revision guard; never overwrite a settings edit made after fixture setup.
if (args.Length is not (2 or 3) || args[0] is not ("setup" or "restore") || args.Length == 3 && args[2] != "production") throw new ArgumentException("setup|restore <workspace> [production]");
var workspace = Path.GetFullPath(args[1]);
bool production = args.Length == 3;
var directory = Path.Combine(workspace, "artifacts", production ? "production" : "design-review", "demo");
Directory.CreateDirectory(directory);
var backupPath = Path.Combine(directory, "original-configuration.json");
var revisionPath = Path.Combine(directory, "fixture-revision.txt");
var store = new ConfigurationStore();
var current = store.Load();
if (args[0] == "restore")
{
    var expected = int.Parse(File.ReadAllText(revisionPath));
    if (current.Routing.Revision != expected) throw new Exception("Settings changed since fixture setup; preserve them for manual review.");
    var original = JsonSerializer.Deserialize<WindowsConfiguration>(File.ReadAllText(backupPath), ConfigurationStore.JsonOptions)!;
    store.Save(original with { Routing = original.Routing with { Revision = checked(expected + 1) } }, expected);
    Console.WriteLine("Original destinations and rules restored; notes retained.");
    return;
}
if (File.Exists(backupPath)) throw new Exception("Fixture backup already exists; do not replace it.");
var vault = Path.Combine(directory, production ? "BeamKeep Recovery Vault" : "BeamKeep Guide Vault");
foreach (var folder in new[] { "Clippings", "Projects", "Sources" }) Directory.CreateDirectory(Path.Combine(vault, folder));
File.WriteAllText(Path.Combine(vault, "Projects", "Research log.md"), "---\nproject: Research methods\n---\n\n# Research log\n\nMy question: how should I compare evidence from different sources?\n\n## Personal synthesis\n\nKeep findings separate from interpretation. This text existed before capture.\n");
DestinationProfile[] destinations = [new("guide-clippings", "Separate clippings", Mode: WriteModes.Create), new("guide-log", "Research log", Mode: WriteModes.ExistingNote), new("guide-sources", "Notes by source", Mode: WriteModes.GroupBySource)];
DestinationLocation[] locations = [SafeVault.Authorize(destinations[0].Id, vault, "Clippings"), SafeVault.AuthorizeExisting(destinations[1].Id, vault, "Projects", "Research log.md"), SafeVault.Authorize(destinations[2].Id, vault, "Sources")];
var configured = new WindowsConfiguration(new(1, current.Routing.Revision + 1, destinations,
    [new("guide-x", "x.example", true, "guide-log"), new("guide-y", "y.example", false, "guide-log"), new("guide-source", "sources.example", false, "guide-sources")], "guide-clippings"), locations);
File.WriteAllText(backupPath, JsonSerializer.Serialize(current, ConfigurationStore.JsonOptions));
store.Save(configured, current.Routing.Revision);
File.WriteAllText(revisionPath, configured.Routing.Revision.ToString());
var session = new NativeSession(store);
var examples = new[] {
    ("https://x.example/evidence", "Evidence and observation", "Record the source of each observation before combining it with your interpretation."),
    ("https://y.example/comparison", "Compare research findings", "Compare how each source collected its evidence. Similar conclusions can come from different methods."),
    ("https://sources.example/method", "Reading a methods section", "Identify the sample, measurement and limitations before interpreting a result."),
    ("https://sources.example/method", "Reading a methods section", "A second passage from the same page belongs in the same source note."),
    ("https://other.example/reading", "Keep a separate clipping", "A separate clipping keeps one captured passage easy to file and review.")
};
var receipts = examples.Select(e => session.Handle(new(1, Guid.NewGuid(), "capture", new(Guid.NewGuid(), e.Item3, e.Item1, null, e.Item2, DateTimeOffset.UtcNow)))).ToArray();
File.WriteAllText(Path.Combine(directory, "capture-receipts.json"), JsonSerializer.Serialize(receipts, ConfigurationStore.JsonOptions));
if (receipts.Any(r => r.Status != "confirmed")) throw new Exception("Fixture delivery did not confirm every local write; inspect receipts.");
File.WriteAllText(Path.Combine(directory, "README.md"), "# Documentation fixture\n\nSynthetic examples delivered through the real NativeSession and local Markdown adapter. This is not browser capture evidence. Five local confirmations: X and Y append to one editable note; two passages share a managed source note; an unmatched page creates a separate clipping. Settings backup is guarded and restored after screenshots.\n");
Console.WriteLine($"Five confirmed local writes in {vault}; settings revision {configured.Routing.Revision}.");
