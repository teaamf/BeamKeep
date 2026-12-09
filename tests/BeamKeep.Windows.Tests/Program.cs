using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using BeamKeep.Windows;

if (args.Length == 3 && args[0] == "--journal-status-probe")
{
    Console.WriteLine(JsonSerializer.Serialize(new NativeSession(new ConfigurationStore(args[1])).Handle(new(1, Guid.NewGuid(), "status", OperationId: Guid.Parse(args[2]))), ConfigurationStore.JsonOptions));
    return;
}
if (args.Length == 4 && args[0] == "--journal-crash-probe")
{
    var probeStore = new ConfigurationStore(args[1]);
    var config = probeStore.Load(); var op = Guid.Parse(args[2]);
    var item = new CapturePayload(op, op.ToString("N"), "https://crash.example/", null, "Crash probe", DateTimeOffset.Parse("2026-10-03T12:00:00Z"));
    using var delivery = new OperationJournal(probeStore.DataDirectory).Begin(item, config.Routing.Destinations[0], config.Routing.Revision);
    if (delivery.Previous is not null) throw new Exception("Unexpected previous operation.");
    if (args[3] != "intent")
    {
        var result = LocalMarkdownAdapter.Deliver(config.Routing.Destinations[0], config.Locations[0], item, probeStore.DataDirectory);
        if (result.Status != "confirmed") throw new Exception("Probe did not write.");
        if (args[3] == "terminal" && delivery.Complete(result).Status != "confirmed") throw new Exception("Probe did not record terminal.");
    }
    Console.WriteLine("READY"); Console.Out.Flush();
    Thread.Sleep(Timeout.Infinite); return;
}

// Compaction child for real kills: holds still at the named step, under the journal mutex, until killed.
if (args.Length == 3 && args[0] == "--journal-compact-kill-probe")
{
    OperationJournal.CompactionStep = s => { if (s == args[2]) { Console.WriteLine("READY"); Console.Out.Flush(); Thread.Sleep(Timeout.Infinite); } };
    new OperationJournal(args[1]).Compact(2);
    Console.WriteLine("STEP_NOT_REACHED"); return;
}
// Compaction child for races: compacts in small batches until the stop file appears, then once more.
if (args.Length == 3 && args[0] == "--journal-compact-race-probe")
{
    int passes = 0, sealedCount = 0, refused = 0;
    Console.WriteLine("READY"); Console.Out.Flush();
    for (bool last = false; ; )
    {
        last = File.Exists(args[2]);
        // Busy or a live file still held open by the delivering process: compaction stops and the
        // next pass resumes it. Any other failure ends the probe and fails the check.
        try { sealedCount += new OperationJournal(args[1]).Compact(last ? 10_000 : 3); passes++; }
        catch (Exception ex) when (ex is IOException || ex is BeamKeepException { Code: "JOURNAL_BUSY" }) { refused++; if (last && refused < 200) { Thread.Sleep(50); continue; } }
        if (last) break;
    }
    Console.WriteLine($"DONE {passes} {sealedCount} {refused}"); return;
}

// Opt-in cost measurement for compaction design §5 and §5a (scripts/measure-journal-ceiling.ps1).
// Fills a new journal with sealed records, then times cold processes. Never part of the suite.
var benchDestination = new DestinationProfile("bench", "Bench", "markdown", "create");
CapturePayload BenchCapture(Guid op) => new(op, op.ToString("N"), "https://bench.example/", null, "Bench", DateTimeOffset.Parse("2026-10-09T12:00:00Z"));
string BenchProcessReport(double milliseconds, string outcome)
{
    using var self = System.Diagnostics.Process.GetCurrentProcess();
    return JsonSerializer.Serialize(new { milliseconds = Math.Round(milliseconds, 1), peakWorkingSetMiB = Math.Round(self.PeakWorkingSet64 / 1048576.0, 1), outcome });
}
if (args.Length == 3 && args[0] is "--journal-bench-status" or "--journal-bench-begin" or "--journal-bench-new")
{
    var watch = System.Diagnostics.Stopwatch.StartNew();
    string outcome;
    if (args[0] == "--journal-bench-status") outcome = new OperationJournal(args[1]).Status(Guid.Parse(args[2])).ToString();
    else
    {
        var op = args[0] == "--journal-bench-new" ? Guid.NewGuid() : Guid.Parse(args[2]);
        using var delivery = new OperationJournal(args[1]).Begin(BenchCapture(op), benchDestination, 1);
        outcome = delivery.Previous?.ToString() ?? "new intent";
    }
    Console.WriteLine(BenchProcessReport(watch.Elapsed.TotalMilliseconds, outcome)); return;
}
if (args.Length == 3 && args[0] == "--journal-ceiling-benchmark")
{
    string benchData = Path.GetFullPath(args[1]);
    int target = int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture);
    // Refuse an existing folder so this can never touch a real journal.
    if (Directory.Exists(benchData) || target is < 1 or >= OperationJournal.MaximumCompactedOperations) throw new ArgumentException("Use a new folder and fewer records than the ceiling.");
    Directory.CreateDirectory(benchData);
    var journal = new OperationJournal(benchData);
    var samples = new List<Guid>();
    var fill = System.Diagnostics.Stopwatch.StartNew();
    for (int i = 0; i < target; i++)
    {
        var op = Guid.NewGuid();
        using (var delivery = journal.Begin(BenchCapture(op), benchDestination, 1)) delivery.Complete(new("confirmed", null));
        if (i % Math.Max(1, target / 5) == 0) samples.Add(op);
        if ((i + 1) % 10_000 == 0) journal.Compact();
    }
    while (journal.Compact() > 0) { }
    fill.Stop();
    string segments = Path.Combine(benchData, "operations-v1", "segments");
    long sealedBytes = Directory.Exists(segments) ? Directory.EnumerateFiles(segments, "seg-*.jsonl").Sum(f => new FileInfo(f).Length) : 0;
    Console.WriteLine(JsonSerializer.Serialize(new { records = target, fillSeconds = Math.Round(fill.Elapsed.TotalSeconds, 1), sealedMiB = Math.Round(sealedBytes / 1048576.0, 1) }));
    foreach (var (mode, op) in samples.Select(s => ("--journal-bench-status", s)).Concat(samples.Select(s => ("--journal-bench-begin", s)))
        .Append(("--journal-bench-status", Guid.NewGuid())).Append(("--journal-bench-new", Guid.Empty)))
    {
        var info = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var argument in new[] { mode, benchData, op.ToString() }) info.ArgumentList.Add(argument);
        var wall = System.Diagnostics.Stopwatch.StartNew();
        using var child = System.Diagnostics.Process.Start(info) ?? throw new Exception("Benchmark child did not start.");
        string report = child.StandardOutput.ReadToEnd(); child.WaitForExit();
        using var childDoc = JsonDocument.Parse(report);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            mode = mode["--journal-bench-".Length..],
            processMilliseconds = Math.Round(wall.Elapsed.TotalMilliseconds, 1),
            child = childDoc.RootElement
        }));
    }
    return;
}

if (args.Length == 3 && args[0] == "--existing-note-probe")
{
    var op = Guid.Parse(args[2]);
    var probe = new NativeSession(new ConfigurationStore(args[1])).Handle(new(1, Guid.NewGuid(), "capture",
        new(op, op.ToString("N"), "https://x.example/process", null, "Process test", DateTimeOffset.Parse("2026-10-03T12:00:00Z"))));
    Console.Write(JsonSerializer.Serialize(probe, ConfigurationStore.JsonOptions));
    return;
}
if (args.Length == 3 && args[0] == "--seed-host-smoke")
{
    var seedDataDir = args[1];
    var seedVault = args[2];
    var seedStore = new ConfigurationStore(seedDataDir);
    var seedLocations = new[]
    {
        SafeVault.Authorize("dest-create", seedVault, "NewNotes"),
        SafeVault.Authorize("dest-append", seedVault, "ByPage"),
        SafeVault.AuthorizeExisting("dest-existing", seedVault, "Existing", "Log.md")
    };
    var seedConfig = new WindowsConfiguration(
        new(1, 1,
            [
                new("dest-create", "New Notes", "markdown", "create"),
                new("dest-append", "By Page", "markdown", "append"),
                new("dest-existing", "Existing Log", "markdown", "append-existing")
            ],
            [
                new("rule-create", "create.example", false, "dest-create", true),
                new("rule-append", "append.example", false, "dest-append", true)
            ],
            null),
        seedLocations);
    seedStore.Save(seedConfig);
    return;
}

int count = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("PASS " + name); count++;
}
var testRoot = Path.Combine(AppContext.BaseDirectory, "test-artifacts", Guid.NewGuid().ToString("N"));
var vault = Path.Combine(testRoot, "vault");
Directory.CreateDirectory(Path.Combine(vault, "Research"));
Directory.CreateDirectory(Path.Combine(testRoot, "state"));
var location = SafeVault.Authorize("research", vault, "Research");
Check(!string.IsNullOrEmpty(location.RootIdentity), "authorization records root file identity");
var store = new ConfigurationStore(Path.Combine(testRoot, "state"));
var configuration = new WindowsConfiguration(
    new(1, 1, [new("research", "Research")], [new("example", "example.com", true, "research")], null),
    [location]);
store.Save(configuration);
Check(store.Load().Routing.Revision == 1, "configuration round-trip");
// Golden characterization (redesign Phase 1): persisted configuration bytes are stable.
// A mismatch is a persisted-format change, never a re-baseline without owner review.
var goldenConfiguration = new WindowsConfiguration(
    new(1, 7, [new("research", "Research")], [new("example", "example.com", true, "research")], null),
    [new DestinationLocation("research", "C:/Vault", "Research", "root-identity", "folder-identity")]);
var goldenConfigurationText = string.Join(Environment.NewLine,
    "{", "  \"routing\": {", "    \"schemaVersion\": 1,", "    \"revision\": 7,", "    \"destinations\": [", "      {",
    "        \"id\": \"research\",", "        \"label\": \"Research\",", "        \"adapterId\": \"markdown\",", "        \"mode\": \"create\"",
    "      }", "    ],", "    \"rules\": [", "      {", "        \"id\": \"example\",", "        \"host\": \"example.com\",",
    "        \"includeSubdomains\": true,", "        \"destinationId\": \"research\",", "        \"enabled\": true", "      }", "    ],",
    "    \"defaultDestinationId\": null", "  },", "  \"locations\": [", "    {", "      \"destinationId\": \"research\",",
    "      \"rootPath\": \"C:/Vault\",", "      \"folder\": \"Research\",", "      \"rootIdentity\": \"root-identity\",",
    "      \"folderIdentity\": \"folder-identity\",", "      \"noteFileName\": null", "    }", "  ]", "}");
var actualGoldenConfiguration = System.Text.Encoding.UTF8.GetString(JsonSerializer.SerializeToUtf8Bytes(goldenConfiguration, ConfigurationStore.JsonOptions));
if (actualGoldenConfiguration != goldenConfigurationText) Console.Error.WriteLine("Golden configuration mismatch; actual serialization:\n" + actualGoldenConfiguration);
Check(actualGoldenConfiguration == goldenConfigurationText, "golden configuration serialization is byte-stable");
Check(JsonSerializer.Deserialize<WindowsConfiguration>(goldenConfigurationText, ConfigurationStore.JsonOptions) is { } parsedGolden
    && parsedGolden.Routing.Revision == 7 && parsedGolden.Locations.Single().NoteFileName is null, "golden configuration bytes load back unchanged");
store.Save(configuration with { Routing = configuration.Routing with { Revision = 2 } });
Check(File.Exists(store.ConfigurationPath + ".previous"), "previous configuration retained");
var savedBeforeOversize = File.ReadAllBytes(store.ConfigurationPath);
bool oversizedConfigurationRefused = false;
try
{
    store.Save(configuration with { Locations = [location with { Folder = new string('a', ConfigurationStore.MaximumConfigurationBytes) }] });
}
catch (BeamKeepException ex) { oversizedConfigurationRefused = ex.Code == "CONFIGURATION_TOO_LARGE"; }
Check(oversizedConfigurationRefused, "oversized configuration refused before replacement");
Check(File.ReadAllBytes(store.ConfigurationPath).SequenceEqual(savedBeforeOversize) && store.Load().Routing.Revision == 2,
    "oversized save preserves readable current configuration");
var session = new NativeSession(store);
foreach (var badRules in new RoutingRule[][] {
    [new("bad", "https://example.com/path", false, "research")],
    [new("", "example.com", false, "research")],
    [new("duplicate", "example.com", false, "research"), new("duplicate", "other.example", false, "research")]
})
{
    bool rejected = false;
    try { store.Save(configuration with { Routing = configuration.Routing with { Rules = badRules } }); }
    catch (BeamKeepException ex) { rejected = ex.Code == "INVALID_CONFIGURATION"; }
    Check(rejected && File.ReadAllBytes(store.ConfigurationPath).SequenceEqual(savedBeforeOversize), "invalid routing configuration refused without replacement");
}
var capture = new CapturePayload(Guid.NewGuid(), "PRIVATE-CANARY-4d9b <script>no</script>", "https://example.com/?private=CANARY", null, "A page", DateTimeOffset.UtcNow);
var request = new NativeRequest(1, Guid.NewGuid(), "capture", capture);
var response = session.Handle(request);
Check(response.Status == "confirmed", "native request creates a confirmed local note (" + response.ErrorCode + ")");
string file = Path.Combine(vault, "Research", $"capture-{capture.OperationId:N}.md");
Check(File.ReadAllText(file).Contains("&lt;script&gt;no&lt;/script&gt;"), "stored text is escaped Markdown");
// Independent disk oracle (redesign Phase 1): read the note back with plain file APIs,
// not the adapter's own verification, and require exactly the rendered entry.
Check(File.ReadAllBytes(file).SequenceEqual(new UTF8Encoding(false).GetBytes(QuoteRenderer.Render(capture))),
    "independent read-back: a confirmed new note holds exactly the rendered entry");
var responseText = JsonSerializer.Serialize(response, ConfigurationStore.JsonOptions);
Check(!responseText.Contains("CANARY") && !responseText.Contains(vault) && !responseText.Contains("example.com"), "response contains no capture or absolute path");
Check(session.Handle(request).Status == "confirmed", "repeated operation returns durable original receipt without another write");
Check(Directory.GetFiles(Path.Combine(vault, "Research")).Length == 1, "repeat leaves one note");
Check(session.Handle(request with { ProtocolVersion = 99 }).ErrorCode == "UNSUPPORTED_PROTOCOL", "unsupported protocol rejected");
Check(session.Handle(request with { DestinationId = "../../outside" }).Status == "rejected", "browser cannot supply a path");
Check(session.Handle(request with { Capture = capture with { OperationId = Guid.NewGuid(), PageUrl = "https://elsewhere.test/" } }).Status == "needsDestination", "unmatched route requests chooser without writing");
Check(SafeVault.Create(location with { RootIdentity = "wrong" }, Guid.NewGuid(), [1]).ErrorCode == "DESTINATION_CHANGED", "changed root identity rejected");
Check(SafeVault.Create(location with { FolderIdentity = "wrong" }, Guid.NewGuid(), [1]).ErrorCode == "DESTINATION_CHANGED", "changed child folder identity rejected");
foreach (var folder in new[] { "..", "../outside", "C:\\outside", "Research:stream", "NUL", "Research." })
{
    bool refused = false;
    try { SafeVault.Authorize("bad", vault, folder); } catch (BeamKeepException) { refused = true; }
    Check(refused, "unsafe configured folder rejected: " + folder);
}
// The shipped executables do not declare longPathAware, so every folder and note
// path here exceeds MAX_PATH wherever the suite runs from.
var deepFolder = "Deep";
while (Path.Combine(vault, deepFolder).Length <= 300) deepFolder = Path.Combine(deepFolder, "nested-research-folder");
Directory.CreateDirectory(Path.Combine(vault, deepFolder));
var deepLocation = SafeVault.Authorize("deep", vault, deepFolder);
Check(deepLocation.FolderIdentity.Length > 0, "folder beyond MAX_PATH authorizes");
var deepCreate = Guid.NewGuid();
Check(SafeVault.Create(deepLocation, deepCreate, [1, 2, 3]).Status == "confirmed" &&
    File.ReadAllBytes(Path.Combine(vault, deepFolder, $"capture-{deepCreate:N}.md")).SequenceEqual(new byte[] { 1, 2, 3 }), "new note beyond MAX_PATH confirmed with exact bytes");
var deepSourceKey = SourceIdentity.FromUrl("https://example.com/deep").Key;
Check(SafeVault.Append(deepLocation, deepSourceKey, Guid.NewGuid(), Encoding.UTF8.GetBytes("> Deep\n")).Status == "confirmed" &&
    ManagedNoteFormat.Inspect(File.ReadAllBytes(Path.Combine(vault, deepFolder, $"source-v1-{deepSourceKey}.md")), deepSourceKey).Count == 1, "managed source note beyond MAX_PATH confirmed");
File.WriteAllText(Path.Combine(vault, deepFolder, "log.md"), "# Log\n");
var deepExisting = SafeVault.AuthorizeExisting("deep-log", vault, deepFolder, "log.md");
Directory.CreateDirectory(Path.Combine(testRoot, "deep-state"));
Check(SafeVault.AppendExisting(deepExisting, Guid.NewGuid(), Encoding.UTF8.GetBytes("> Deep\n"), Path.Combine(testRoot, "deep-state")).Status == "confirmed" &&
    File.ReadAllText(Path.Combine(vault, deepFolder, "log.md")) == "# Log\n\n> Deep\n", "existing note beyond MAX_PATH appended");
// Independent disk oracle (redesign Phase 1): exact existing-note bytes for each separator
// and newline case, read back with plain file APIs rather than the writer's own readback.
Directory.CreateDirectory(Path.Combine(vault, "ExistingOracle"));
Directory.CreateDirectory(Path.Combine(testRoot, "existing-oracle-state"));
bool existingOracleOk = true;
foreach (var (name, prior, expected) in new (string, string, string)[]
{
    ("empty.md", "", "> A\n> B\n"),
    ("no-newline.md", "text", "text\n\n> A\n> B\n"),
    ("one-newline.md", "text\n", "text\n\n> A\n> B\n"),
    ("blank-line.md", "text\n\n", "text\n\n> A\n> B\n"),
    ("crlf.md", "# Log\r\nline\r\n", "# Log\r\nline\r\n\r\n> A\r\n> B\r\n"),
})
{
    var oraclePath = Path.Combine(vault, "ExistingOracle", name);
    File.WriteAllBytes(oraclePath, new UTF8Encoding(false).GetBytes(prior));
    var oracleLocation = SafeVault.AuthorizeExisting("oracle", vault, "ExistingOracle", name);
    var oracleResult = SafeVault.AppendExisting(oracleLocation, Guid.NewGuid(), new UTF8Encoding(false).GetBytes("> A\n> B\n"), Path.Combine(testRoot, "existing-oracle-state"));
    existingOracleOk &= oracleResult.Status == "confirmed" && File.ReadAllBytes(oraclePath).SequenceEqual(new UTF8Encoding(false).GetBytes(expected));
}
Check(existingOracleOk, "independent read-back: an existing note holds its prior bytes, one separator and the entry in its newline style");
async Task<NativeResponse> Framed(string json)
{
    var bytes = Encoding.UTF8.GetBytes(json);
    using var input = new MemoryStream();
    byte[] prefix = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(prefix, (uint)bytes.Length);
    input.Write(prefix); input.Write(bytes); input.Position = 0;
    using var output = new MemoryStream();
    await session.RunAsync(input, output);
    var all = output.ToArray();
    Check(all.Length >= 4 && BinaryPrimitives.ReadUInt32LittleEndian(all) == all.Length - 4, "response framing exact");
    return JsonSerializer.Deserialize<NativeResponse>(all.AsSpan(4), ConfigurationStore.JsonOptions)!;
}
var id = Guid.NewGuid();
Check((await Framed($$"""{"protocolVersion":1,"requestId":"{{id}}","operation":"handshake"}""")).Status == "ready", "binary framed handshake");
Check((await Framed($$"""{"protocolVersion":1,"protocolVersion":1,"requestId":"{{id}}","operation":"handshake"}""")).ErrorCode == "INVALID_MESSAGE", "duplicate JSON properties rejected");
Check((await Framed($$"""{"protocolVersion":1,"requestId":"{{id}}","operation":"handshake","path":"private"}""")).ErrorCode == "INVALID_MESSAGE", "unknown JSON properties rejected");
using (var input = new MemoryStream(new byte[] { 255, 255, 255, 127 }))
using (var output = new MemoryStream())
{
    await session.RunAsync(input, output);
    Check(Encoding.UTF8.GetString(output.ToArray()).Contains("INVALID_MESSAGE_SIZE"), "oversized frame refused before payload allocation");
}
foreach (var truncated in new byte[][] { [1], [1, 0], [1, 0, 0], [8, 0, 0, 0, 123, 34] })
{
    using var input = new MemoryStream(truncated);
    using var output = new MemoryStream();
    await session.RunAsync(input, output);
    Check(output.Length == 0, "truncated frame terminates without a receipt");
}
using (var input = new MemoryStream(new byte[] { 2, 0, 0, 0, 0xC3, 0x28 }))
using (var output = new MemoryStream())
{
    await session.RunAsync(input, output);
    Check(Encoding.UTF8.GetString(output.ToArray()).Contains("INVALID_MESSAGE"), "invalid UTF-8 rejected");
}
var nestedDuplicate = JsonSerializer.Serialize(request, ConfigurationStore.JsonOptions).Replace("\"text\":", "\"text\":\"PRIVATE-CANARY\",\"text\":");
Check((await Framed(nestedDuplicate)).ErrorCode == "INVALID_MESSAGE", "nested duplicate rejected before capture delivery");
var nestedUnknown = JsonSerializer.Serialize(request, ConfigurationStore.JsonOptions).Replace("\"text\":", "\"path\":\"../outside\",\"text\":");
Check((await Framed(nestedUnknown)).ErrorCode == "INVALID_MESSAGE", "nested unknown property rejected before capture delivery");
Check(Directory.GetFiles(Path.Combine(vault, "Research")).Length == 1, "malformed frames leave destination unchanged");
Check(!Directory.GetFiles(store.DataDirectory).Any(p => File.ReadAllText(p).Contains("PRIVATE-CANARY")), "configuration state contains no captured body");
var sourceKey = SourceIdentity.FromUrl("https://example.com/article").Key;
var appendOperation = Guid.NewGuid();
var block = ManagedNoteFormat.Block(appendOperation, Encoding.UTF8.GetBytes("> A managed capture\n"));
byte[] managed = [.. ManagedNoteFormat.Start(sourceKey), .. block];
Check(ManagedNoteFormat.Inspect(managed, sourceKey).Contains(appendOperation), "managed note recognizes completed operation");
foreach (var invalid in new byte[][] { managed[..^1], [.. managed, .. block], Encoding.UTF8.GetBytes("ordinary user note") })
{
    bool refused = false;
    try { ManagedNoteFormat.Inspect(invalid, sourceKey); } catch (BeamKeepException) { refused = true; }
    Check(refused, "managed note rejects truncation duplicate or unrelated content");
}
var altered = (byte[])managed.Clone(); altered[altered.Length - 35] ^= 1;
bool alterationRefused = false;
try { ManagedNoteFormat.Inspect(altered, sourceKey); } catch (BeamKeepException) { alterationRefused = true; }
Check(alterationRefused, "managed note rejects altered capture bytes");
Directory.CreateDirectory(Path.Combine(vault, "Append"));
var appendLocation = SafeVault.Authorize("append", vault, "Append");
var firstAppend = Guid.NewGuid(); var secondAppend = Guid.NewGuid();
Check(SafeVault.Append(appendLocation, sourceKey, firstAppend, Encoding.UTF8.GetBytes("> First\n")).Status == "confirmed", "append creates managed source note");
Check(SafeVault.Append(appendLocation, sourceKey, secondAppend, Encoding.UTF8.GetBytes("> Second\n")).Status == "confirmed", "append adds second capture");
var appendFile = Path.Combine(vault, "Append", $"source-v1-{sourceKey}.md");
var beforeReplay = File.ReadAllBytes(appendFile);
Check(ManagedNoteFormat.Inspect(beforeReplay, sourceKey).Count == 2, "append retains both complete operations");
Check(SafeVault.Append(appendLocation, sourceKey, firstAppend, Encoding.UTF8.GetBytes("> First\n")).Status == "unknown" && beforeReplay.SequenceEqual(File.ReadAllBytes(appendFile)), "append replay leaves existing bytes unchanged");
using (var held = new FileStream(appendFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    Check(SafeVault.Append(appendLocation, sourceKey, Guid.NewGuid(), [1]).ErrorCode == "DESTINATION_BUSY", "append refuses locked note");
File.AppendAllText(appendFile, "User alteration");
var edited = File.ReadAllBytes(appendFile);
Check(SafeVault.Append(appendLocation, sourceKey, Guid.NewGuid(), [1]).Status == "rejected" && edited.SequenceEqual(File.ReadAllBytes(appendFile)), "append preserves edited note by refusing mutation");
var concurrentKey = SourceIdentity.FromUrl("https://example.com/concurrent").Key;
var concurrentIds = Enumerable.Range(0, 12).Select(_ => Guid.NewGuid()).ToArray();
using var startGate = new ManualResetEventSlim(false);
var writers = concurrentIds.Select(id => Task.Run(() => { startGate.Wait(); return (Id: id, Result: SafeVault.Append(appendLocation, concurrentKey, id, Encoding.UTF8.GetBytes("> Concurrent\n"))); })).ToArray();
startGate.Set();
var outcomes = await Task.WhenAll(writers);
var concurrentFile = Path.Combine(vault, "Append", $"source-v1-{concurrentKey}.md");
var committed = ManagedNoteFormat.Inspect(File.ReadAllBytes(concurrentFile), concurrentKey);
Check(outcomes.Any(x => x.Result.Status == "confirmed") && outcomes.All(x => x.Result.Status == "confirmed" || x.Result is { Status: "rejected", ErrorCode: "DESTINATION_BUSY" }), "concurrent appends either confirm or report busy");
Check(committed.SetEquals(outcomes.Where(x => x.Result.Status == "confirmed").Select(x => x.Id)), "concurrent append receipts exactly match complete file operations");
var outsideTarget = Path.Combine(testRoot, "outside-sentinel.md");
File.WriteAllText(outsideTarget, "outside sentinel");
var hardlinkKey = SourceIdentity.FromUrl("https://example.com/hardlink").Key;
var hardlinkPath = Path.Combine(vault, "Append", $"source-v1-{hardlinkKey}.md");
if (!TestNative.CreateHardLink(hardlinkPath, outsideTarget, IntPtr.Zero)) throw new Exception("Hardlink setup failed");
Check(SafeVault.Append(appendLocation, hardlinkKey, Guid.NewGuid(), [1]).ErrorCode == "UNSAFE_DESTINATION", "append rejects pre-existing hardlink");
Check(File.ReadAllText(outsideTarget) == "outside sentinel", "append hardlink rejection preserves outside target");
var appendConfigStore = new ConfigurationStore(Path.Combine(testRoot, "append-state"));
appendConfigStore.Save(new(new(1, 1, [new("append", "Append", "obsidian", "append")], [], "append"), [appendLocation]));
var appendSession = new NativeSession(appendConfigStore);
var routedCapture = capture with { OperationId = Guid.NewGuid(), PageUrl = "https://example.com/routed#one" };
Check(appendSession.Handle(new(1, Guid.NewGuid(), "capture", routedCapture)).Status == "confirmed", "native capture delivers configured append mode");
Check(appendSession.Handle(new(1, Guid.NewGuid(), "capture", routedCapture with { OperationId = Guid.NewGuid(), PageUrl = "https://example.com/routed#two" })).Status == "confirmed", "native captures sharing source append together");
var routedKey = SourceIdentity.FromUrl(routedCapture.PageUrl).Key;
Check(ManagedNoteFormat.Inspect(File.ReadAllBytes(Path.Combine(vault, "Append", $"source-v1-{routedKey}.md")), routedKey).Count == 2, "native append groups fragment variants");
// Independent disk oracle (redesign Phase 1): parse the managed note with a test-owned
// reader of the persisted v1 format instead of ManagedNoteFormat.Inspect.
static List<(string OperationId, byte[] Rendered)>? ReadManagedNoteIndependently(byte[] note, string key)
{
    var utf8 = new UTF8Encoding(false);
    var header = utf8.GetBytes($"<!-- beamkeep-source-v1:{key} -->\n");
    if (!note.AsSpan().StartsWith(header)) return null;
    var blocks = new List<(string, byte[])>(); int at = header.Length;
    var end = utf8.GetBytes("\n<!-- beamkeep-capture-end -->\n");
    while (at < note.Length)
    {
        int lineEnd = Array.IndexOf(note, (byte)'\n', at); if (lineEnd < 0) return null;
        var m = System.Text.RegularExpressions.Regex.Match(utf8.GetString(note, at, lineEnd - at), "^<!-- beamkeep-capture-v1:([0-9a-f]{32}):([0-9]+):([0-9a-f]{64}) -->$");
        if (!m.Success) return null;
        int length = int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), start = lineEnd + 1;
        if (start + length + end.Length > note.Length) return null;
        var rendered = note.AsSpan(start, length).ToArray();
        if (Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(rendered)).ToLowerInvariant() != m.Groups[3].Value) return null;
        if (!note.AsSpan(start + length, end.Length).SequenceEqual(end)) return null;
        blocks.Add((m.Groups[1].Value, rendered)); at = start + length + end.Length;
    }
    return blocks;
}
var groupedBlocks = ReadManagedNoteIndependently(File.ReadAllBytes(Path.Combine(vault, "Append", $"source-v1-{routedKey}.md")), routedKey);
Check(groupedBlocks is { Count: 2 } && groupedBlocks[0].OperationId == routedCapture.OperationId.ToString("N")
    && groupedBlocks[0].Rendered.SequenceEqual(new UTF8Encoding(false).GetBytes(QuoteRenderer.Render(routedCapture)))
    && groupedBlocks[1].OperationId != groupedBlocks[0].OperationId
    && groupedBlocks[1].Rendered.SequenceEqual(new UTF8Encoding(false).GetBytes(QuoteRenderer.Render(routedCapture with { PageUrl = "https://example.com/routed#two" }))),
    "independent read-back: a grouped note holds exactly its header and verified capture blocks");
Check(appendSession.Handle(new(1, Guid.NewGuid(), "capture", routedCapture with { OperationId = Guid.NewGuid(), FrameUrl = "about:blank" })).ErrorCode == "UNSUPPORTED_APPEND_SOURCE", "opaque frame cannot inherit append identity from parent page");

// Stale editors must not replace a newer snapshot, even when they save simultaneously.
var editorStore = new ConfigurationStore(Path.Combine(testRoot, "editors"));
editorStore.Save(configuration, expectedRevision: 0);
using var editorGate = new ManualResetEventSlim(false);
var editors = Enumerable.Range(0, 2).Select(i => Task.Run(() =>
{
    editorGate.Wait();
    try
    {
        new ConfigurationStore(editorStore.DataDirectory).Save(configuration with
        {
            Routing = configuration.Routing with { Revision = 2, Destinations = [new("research", "Editor " + i)] }
        }, expectedRevision: 1);
        return "saved";
    }
    catch (BeamKeepException ex) { return ex.Code; }
})).ToArray();
editorGate.Set();
var editorOutcomes = await Task.WhenAll(editors);
Check(editorOutcomes.Count(x => x == "saved") == 1 && editorOutcomes.Count(x => x == "CONFIGURATION_CHANGED") == 1,
    "simultaneous editors cannot overwrite each other's changes");
var latestEditorBytes = File.ReadAllBytes(editorStore.ConfigurationPath);
bool staleRefused = false;
try { editorStore.Save(configuration with { Routing = configuration.Routing with { Revision = 3 } }, expectedRevision: 1); }
catch (BeamKeepException ex) { staleRefused = ex.Code == "CONFIGURATION_CHANGED"; }
Check(staleRefused && latestEditorBytes.SequenceEqual(File.ReadAllBytes(editorStore.ConfigurationPath)), "stale settings save preserves the latest bytes");
editorStore.Save(editorStore.Load() with { Routing = editorStore.Load().Routing with { Revision = 3 } }, expectedRevision: 2);
Check(editorStore.Load().Routing.Revision == 3, "reloaded settings can be saved with the current revision");
var absentStore = new ConfigurationStore(Path.Combine(testRoot, "missing-editor"));
bool removedRefused = false;
try { absentStore.Save(configuration, expectedRevision: 1); }
catch (BeamKeepException ex) { removedRefused = ex.Code == "CONFIGURATION_CHANGED"; }
Check(removedRefused && !File.Exists(absentStore.ConfigurationPath), "removed settings cannot be recreated by a stale editor");

var markdownStore = new ConfigurationStore(Path.Combine(testRoot, "markdown-state"));
markdownStore.Save(configuration with { Routing = configuration.Routing with { Destinations = [new("research", "Markdown", "markdown")] } });
var markdownCapture = capture with { OperationId = Guid.NewGuid() };
Check(new NativeSession(markdownStore).Handle(new(1, Guid.NewGuid(), "capture", markdownCapture)).Status == "confirmed",
    "destination-neutral Markdown adapter delivers a real note");
Check(LocalMarkdownAdapter.Deliver(new("research", "Unsupported", "remote"), location, capture).ErrorCode == "UNSUPPORTED_ADAPTER",
    "unregistered adapter cannot silently use a local destination");
int faultCalls = 0;
var faultSession = new NativeSession(markdownStore, (_, _, _, _) => { faultCalls++; throw new InvalidOperationException("Injected adapter fault."); });
var faultCapture = capture with { OperationId = Guid.NewGuid() };
var faultResponse = faultSession.Handle(new(1, Guid.NewGuid(), "capture", faultCapture));
Check(faultResponse is { Status: "unknown", ErrorCode: "DELIVERY_INTERRUPTED" } && faultCalls == 1, "unexpected adapter exception reports unknown instead of ending the host");
Check(faultSession.Handle(new(1, Guid.NewGuid(), "status", OperationId: faultCapture.OperationId)) is { Status: "unknown", ErrorCode: "DELIVERY_INTERRUPTED" },
    "unexpected adapter exception is journaled as unknown");
Check(faultSession.Handle(new(1, Guid.NewGuid(), "capture", faultCapture)).Status == "unknown" && faultCalls == 1, "unexpected adapter exception is never retried");
var faultFrame = JsonSerializer.SerializeToUtf8Bytes(new NativeRequest(1, Guid.NewGuid(), "capture", capture with { OperationId = Guid.NewGuid() }), ConfigurationStore.JsonOptions);
using (var input = new MemoryStream())
using (var output = new MemoryStream())
{
    byte[] prefix = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(prefix, (uint)faultFrame.Length);
    input.Write(prefix); input.Write(faultFrame); input.Position = 0;
    await faultSession.RunAsync(input, output);
    var framed = output.ToArray();
    Check(framed.Length > 4 && JsonSerializer.Deserialize<NativeResponse>(framed.AsSpan(4), ConfigurationStore.JsonOptions)!.Status == "unknown",
        "native session answers an unexpected adapter exception with a framed unknown response");
}

// Valid maximum-length Unicode labels/IDs exceed the former 64 KiB response cap.
var largeStore = new ConfigurationStore(Path.Combine(testRoot, "large-chooser"));
var profiles = Enumerable.Range(0, 100).Select(i => new DestinationProfile(new string('研', 96) + i.ToString("D3"), new string('研', 200))).ToArray();
largeStore.Save(new(new(1, 1, profiles, [], null), profiles.Select(d => location with { DestinationId = d.Id }).ToArray()));
var largeRequest = JsonSerializer.SerializeToUtf8Bytes(new NativeRequest(1, Guid.NewGuid(), "capture", capture), ConfigurationStore.JsonOptions);
using (var input = new MemoryStream())
using (var output = new MemoryStream())
{
    byte[] prefix = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(prefix, (uint)largeRequest.Length);
    input.Write(prefix); input.Write(largeRequest); input.Position = 0;
    await new NativeSession(largeStore).RunAsync(input, output);
    var responseBytes = output.ToArray();
    Check(responseBytes.Length > 65536 && responseBytes.Length - 4 <= NativeSession.MaximumResponseBytes &&
        BinaryPrimitives.ReadUInt32LittleEndian(responseBytes) == responseBytes.Length - 4, "maximum Unicode chooser fits the bounded native response");
    var largeResponse = JsonSerializer.Deserialize<NativeResponse>(responseBytes.AsSpan(4), ConfigurationStore.JsonOptions)!;
    Check(largeResponse.Status == "needsDestination" && largeResponse.Destinations?.Count == 100,
        "all configured Unicode destinations reach the chooser");
}
// Existing-note destinations preserve user content and reserve operations outside
// the vault, so replay protection does not depend on editable Markdown markers.
var existingFolder = Path.Combine(vault, "Existing");
Directory.CreateDirectory(existingFolder);
var existingFile = Path.Combine(existingFolder, "Research log.md");
byte[] originalNote = [0xef, 0xbb, 0xbf, .. Encoding.UTF8.GetBytes("---\r\ntags: [research]\r\n---\r\n# My research\r\nKeep my own words: café 🌍")];
File.WriteAllBytes(existingFile, originalNote);
var existingLocation = SafeVault.AuthorizeExisting("existing", vault, "Existing", "Research log.md");
Check(existingLocation.NoteFileName == "Research log.md", "existing-note authorization records only the selected filename");
Check(File.ReadAllBytes(existingFile).SequenceEqual(originalNote), "existing-note authorization does not modify the note");
var existingStore = new ConfigurationStore(Path.Combine(testRoot, "existing-state"));
var existingConfiguration = new WindowsConfiguration(new(1, 1, [new("existing", "Research log", "markdown", "append-existing")],
    [new("x", "x.example", false, "existing"), new("y", "y.example", false, "existing")], null), [existingLocation]);
existingStore.Save(existingConfiguration);
Check(existingStore.Load().Locations.Single().NoteFileName == "Research log.md", "existing-note settings round-trip");
var existingSession = new NativeSession(existingStore);
var existingCapture = capture with { OperationId = Guid.NewGuid(), Text = "First chosen-note excerpt", PageUrl = "https://x.example/article" };
var existingRequest = new NativeRequest(1, Guid.NewGuid(), "capture", existingCapture);
Check(existingSession.Handle(existingRequest).Status == "confirmed", "domain X appends to the chosen existing note");
var afterFirstExisting = File.ReadAllBytes(existingFile);
Check(afterFirstExisting.AsSpan(0, originalNote.Length).SequenceEqual(originalNote), "append preserves BOM frontmatter Unicode and all original bytes");
Check(Encoding.UTF8.GetString(afterFirstExisting).Contains("\r\n\r\n> First chosen\\-note excerpt\r\n"), "append separates paragraphs and follows existing CRLF line endings");
File.AppendAllText(existingFile, "\r\nMy added observation.\r\n");
var editedExisting = File.ReadAllBytes(existingFile);
Check(existingSession.Handle(existingRequest).Status == "confirmed" && File.ReadAllBytes(existingFile).SequenceEqual(editedExisting), "historical receipt after a user edit leaves the note unchanged");
var secondExisting = existingCapture with { OperationId = Guid.NewGuid(), Text = "Second source", PageUrl = "https://y.example/article" };
Check(existingSession.Handle(new(1, Guid.NewGuid(), "capture", secondExisting)).Status == "confirmed", "domain Y appends to the same selected note after a user edit");
Check(File.ReadAllBytes(existingFile).AsSpan(0, editedExisting.Length).SequenceEqual(editedExisting), "subsequent capture preserves user edits and earlier captures");
Check(Directory.GetFiles(existingFolder).Length == 1, "different sources create no additional notes for an existing-note destination");
// Obsidian-style safe save replaces the file without changing the authorized path.
var replacement = Path.Combine(existingFolder, "editor-save.tmp");
File.WriteAllText(replacement, "# Rewritten by the editor\n\nNew content.\n");
File.Move(replacement, existingFile, overwrite: true);
var replacementBytes = File.ReadAllBytes(existingFile);
Check(new NativeSession(new ConfigurationStore(existingStore.DataDirectory)).Handle(existingRequest).Status == "confirmed" &&
    File.ReadAllBytes(existingFile).SequenceEqual(replacementBytes), "replay protection survives note replacement and a fresh native session");
Check(existingSession.Handle(new(1, Guid.NewGuid(), "capture", secondExisting with { OperationId = Guid.NewGuid() })).Status == "confirmed" &&
    File.ReadAllBytes(existingFile).AsSpan(0, replacementBytes.Length).SequenceEqual(replacementBytes), "new captures accept an editor's ordinary file replacement");
var reservations = Path.Combine(existingStore.DataDirectory, "append-operations");
Check(Directory.GetFiles(reservations).All(p => File.ReadAllText(p) == "beamkeep-append-reservation-v1\n"), "operation receipts contain neither captured text nor destination paths");
var interruptedId = Guid.NewGuid();
File.WriteAllText(Path.Combine(reservations, $"{interruptedId:N}.reserved"), "");
var beforeInterruptedReplay = File.ReadAllBytes(existingFile);
Check(existingSession.Handle(new(1, Guid.NewGuid(), "capture", existingCapture with { OperationId = interruptedId })).Status == "unknown" &&
    File.ReadAllBytes(existingFile).SequenceEqual(beforeInterruptedReplay), "an incomplete durable reservation prevents append after a simulated interrupted attempt");
var busyId = Guid.NewGuid();
using (var held = new FileStream(existingFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    Check(SafeVault.AppendExisting(existingLocation, busyId, Encoding.UTF8.GetBytes("> Busy\n"), existingStore.DataDirectory).ErrorCode == "DESTINATION_BUSY", "locked existing note reports busy before mutation");
Check(!File.Exists(Path.Combine(reservations, $"{busyId:N}.reserved")), "preflight busy rejection does not reserve an operation");
Check(SafeVault.AppendExisting(existingLocation, busyId, Encoding.UTF8.GetBytes("> Busy\n"), existingStore.DataDirectory).Status == "confirmed", "a rejected busy operation can be retried after the lock is released");
using var existingGate = new ManualResetEventSlim(false);
var existingWriters = Enumerable.Range(0, 12).Select(_ => Task.Run(() => {
    var op = Guid.NewGuid(); existingGate.Wait();
    return (Id: op, Result: SafeVault.AppendExisting(existingLocation, op, Encoding.UTF8.GetBytes($"> {op:N}\n"), existingStore.DataDirectory));
})).ToArray();
existingGate.Set();
var existingOutcomes = await Task.WhenAll(existingWriters);
string concurrentExistingText = File.ReadAllText(existingFile);
Check(existingOutcomes.Any(x => x.Result.Status == "confirmed") && existingOutcomes.All(x => x.Result.Status == "confirmed" || x.Result is { Status: "rejected", ErrorCode: "DESTINATION_BUSY" }), "concurrent existing-note writers confirm or reject as busy");
Check(existingOutcomes.All(x => concurrentExistingText.Contains(x.Id.ToString("N")) == (x.Result.Status == "confirmed")), "existing-note concurrency receipts match the appended captures");
async Task<(Guid Id, NativeResponse Response)> ProcessAppend(Guid op)
{
    var info = new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "BeamKeep.Windows.Tests.exe"))
    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
    info.ArgumentList.Add("--existing-note-probe"); info.ArgumentList.Add(existingStore.DataDirectory); info.ArgumentList.Add(op.ToString());
    using var process = System.Diagnostics.Process.Start(info) ?? throw new Exception("Probe did not launch");
    var output = process.StandardOutput.ReadToEndAsync(); var errors = process.StandardError.ReadToEndAsync();
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
    try { await process.WaitForExitAsync(timeout.Token); }
    catch (OperationCanceledException) { process.Kill(); throw new Exception("Probe timed out"); }
    if (process.ExitCode != 0 || (await errors).Length != 0) throw new Exception("Probe failed");
    return (op, JsonSerializer.Deserialize<NativeResponse>(await output, ConfigurationStore.JsonOptions)!);
}
var processOutcomes = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => ProcessAppend(Guid.NewGuid())));
var processNote = File.ReadAllText(existingFile);
Check(processOutcomes.Any(x => x.Response.Status == "confirmed") && processOutcomes.All(x => x.Response.Status == "confirmed" || x.Response is { Status: "rejected", ErrorCode: "DESTINATION_BUSY" }), "separate native-session processes confirm or reject as busy");
Check(processOutcomes.All(x => processNote.Contains(x.Id.ToString("N")) == (x.Response.Status == "confirmed")), "cross-process delivery receipts exactly match existing-note content");
var duplicateProcessId = Guid.NewGuid();
var duplicateOutcomes = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => ProcessAppend(duplicateProcessId)));
var duplicateText = File.ReadAllText(existingFile);
Check(duplicateOutcomes.Any(x => x.Response.Status == "confirmed") && duplicateText.Split(duplicateProcessId.ToString("N")).Length == 2 &&
    duplicateOutcomes.All(x => x.Response.Status is "confirmed" or "unknown" || x.Response is { Status: "rejected", ErrorCode: "DESTINATION_BUSY" }), "competing processes delivering one operation append exactly once");
var otherExistingFile = Path.Combine(existingFolder, "Other.md");
File.WriteAllText(otherExistingFile, "# Another note\n");
var otherLocation = SafeVault.AuthorizeExisting("other", vault, "Existing", "Other.md");
Check(SafeVault.AppendExisting(otherLocation, duplicateProcessId, [65], existingStore.DataDirectory).Status == "unknown" &&
    File.ReadAllText(otherExistingFile) == "# Another note\n", "the same operation cannot be replayed into another existing-note destination");
var absentReservationDirectory = Path.Combine(testRoot, "absent-reservation-state");
var beforeMissingState = File.ReadAllBytes(existingFile);
Check(SafeVault.AppendExisting(existingLocation, Guid.NewGuid(), [65], absentReservationDirectory).Status == "rejected" &&
    File.ReadAllBytes(existingFile).SequenceEqual(beforeMissingState), "unavailable reservation storage prevents note mutation");
File.Delete(existingFile);
Check(SafeVault.AppendExisting(existingLocation, Guid.NewGuid(), [1], existingStore.DataDirectory).ErrorCode == "DESTINATION_UNAVAILABLE" && !File.Exists(existingFile), "a removed existing note is never silently recreated");
if (!TestNative.CreateHardLink(existingFile, outsideTarget, IntPtr.Zero)) throw new Exception("Existing-note hardlink setup failed");
Check(SafeVault.AppendExisting(existingLocation, Guid.NewGuid(), [1], existingStore.DataDirectory).ErrorCode == "UNSAFE_DESTINATION" && File.ReadAllText(outsideTarget) == "outside sentinel", "existing-note append rejects hardlinks without touching their targets");
bool hardlinkAuthorizationRefused = false;
try { SafeVault.AuthorizeExisting("bad", vault, "Existing", "Research log.md"); } catch (BeamKeepException ex) { hardlinkAuthorizationRefused = ex.Code == "UNSAFE_DESTINATION"; }
Check(hardlinkAuthorizationRefused, "note picker authorization rejects a hardlinked file");
File.Delete(existingFile);
foreach (var invalidBytes in new byte[][] { [0xff, 0xfe, 65, 0], [0xc3, 0x28], [65, 0, 66] })
{
    File.WriteAllBytes(existingFile, invalidBytes);
    var encodingOperation = Guid.NewGuid();
    Check(SafeVault.AppendExisting(existingLocation, encodingOperation, [65], existingStore.DataDirectory).ErrorCode == "INVALID_NOTE_ENCODING" &&
        File.ReadAllBytes(existingFile).SequenceEqual(invalidBytes) && !File.Exists(Path.Combine(reservations, $"{encodingOperation:N}.reserved")), "invalid or UTF-16 existing note is preserved without reserving or appending");
}
File.WriteAllBytes(existingFile, []);
Check(SafeVault.AppendExisting(existingLocation, Guid.NewGuid(), Encoding.UTF8.GetBytes("> Empty note\n"), existingStore.DataDirectory).Status == "confirmed" &&
    File.ReadAllText(existingFile) == "> Empty note\n", "an empty existing Markdown note receives its first capture");
Check(SafeVault.AppendExisting(existingLocation with { FolderIdentity = "changed" }, Guid.NewGuid(), [65], existingStore.DataDirectory).ErrorCode == "DESTINATION_CHANGED", "existing-note delivery still pins its authorized folder identity");
File.WriteAllBytes(existingFile, Enumerable.Repeat((byte)' ', ManagedNoteFormat.MaximumNoteBytes).ToArray());
var oversizeOperation = Guid.NewGuid();
Check(SafeVault.AppendExisting(existingLocation, oversizeOperation, [65], existingStore.DataDirectory).ErrorCode == "NOTE_TOO_LARGE" &&
    new FileInfo(existingFile).Length == ManagedNoteFormat.MaximumNoteBytes && !File.Exists(Path.Combine(reservations, $"{oversizeOperation:N}.reserved")), "oversize append is rejected before mutation or reservation");
foreach (var invalidName in new[] { "../outside.md", "..\\outside.md", "C:\\outside.md", "note.md:stream", "NUL.md", "note.txt", "note.md.", "" })
{
    bool refused = false;
    try { existingStore.Save(existingConfiguration with { Locations = [existingLocation with { NoteFileName = invalidName }] }); }
    catch (BeamKeepException ex) { refused = ex.Code == "INVALID_CONFIGURATION"; }
    Check(refused, "invalid existing-note filename refused in settings: " + invalidName);
}
foreach (var badExisting in new[] {
    existingConfiguration with { Locations = [existingLocation with { NoteFileName = null }] },
    existingConfiguration with { Routing = existingConfiguration.Routing with { Destinations = [new("existing", "Wrong mode", "markdown", "create")] } }
})
{
    bool refused = false;
    try { ConfigurationStore.Validate(badExisting); } catch (BeamKeepException ex) { refused = ex.Code == "INVALID_CONFIGURATION"; }
    Check(refused, "existing-note metadata and destination mode must agree");
}
var legacyOptions = new JsonSerializerOptions(ConfigurationStore.JsonOptions) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
var legacyConfiguration = JsonSerializer.Deserialize<WindowsConfiguration>(JsonSerializer.Serialize(configuration, legacyOptions), ConfigurationStore.JsonOptions)!;
ConfigurationStore.Validate(legacyConfiguration);
Check(legacyConfiguration.Locations.Single().NoteFileName is null, "old configurations without noteFileName remain compatible");
var uiStore = new ConfigurationStore(Path.Combine(testRoot, "ui-editor"));
uiStore.Save(configuration);
var uiEditor = new ConfigurationEditor(uiStore);
uiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = "research" } });
Check(uiEditor.Current.Routing.DefaultDestinationId == "research" && uiEditor.UndoCount == 1 && uiStore.Load().Routing.Revision == 2, "settings editor commits and records a reversible snapshot");
uiEditor.Undo();
Check(uiEditor.Current.Routing.DefaultDestinationId is null && uiEditor.UndoCount == 0 && uiStore.Load().Routing.Revision == 3 && File.Exists(file), "settings undo restores routing with a new revision and leaves notes intact");
uiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = "research" } });
var otherEditor = new ConfigurationEditor(uiStore);
otherEditor.Commit(c => c with { Routing = c.Routing with { Destinations = [new("research", "Renamed elsewhere")] } });
var beforeUiConflict = File.ReadAllBytes(uiStore.ConfigurationPath);
bool staleUndo = false;
try { uiEditor.Undo(); } catch (BeamKeepException ex) { staleUndo = ex.Code == "CONFIGURATION_CHANGED"; }
Check(staleUndo && uiEditor.UndoCount == 1 && File.ReadAllBytes(uiStore.ConfigurationPath).SequenceEqual(beforeUiConflict), "stale undo preserves newer settings and its recovery snapshot");
uiEditor.Reload();
Check(uiEditor.Current.Routing.Destinations.Single().Label == "Renamed elsewhere" && uiEditor.UndoCount == 0, "reload adopts saved settings and clears stale undo history");
var uiSnapshot = uiEditor.Current;
bool invalidUiSave = false;
try { uiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = "absent" } }); } catch (BeamKeepException ex) { invalidUiSave = ex.Code == "INVALID_CONFIGURATION"; }
Check(invalidUiSave && uiEditor.Current == uiSnapshot && uiEditor.UndoCount == 0 && File.ReadAllBytes(uiStore.ConfigurationPath).SequenceEqual(beforeUiConflict), "invalid edit preserves both the visible snapshot and saved settings");
for (int i = 0; i < 23; i++) uiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = i % 2 == 0 ? "research" : null } });
Check(uiEditor.UndoCount == 20, "settings undo history is bounded to twenty snapshots");
var brokenUiStore = new ConfigurationStore(Path.Combine(testRoot, "broken-ui-editor"));
Directory.CreateDirectory(brokenUiStore.DataDirectory); File.WriteAllText(brokenUiStore.ConfigurationPath, "{broken");
var brokenUiEditor = new ConfigurationEditor(brokenUiStore); bool brokenUiRefused = false;
try { brokenUiEditor.Commit(_ => configuration); } catch (BeamKeepException) { brokenUiRefused = true; }
Check(!brokenUiEditor.CanSave && brokenUiRefused && File.ReadAllText(brokenUiStore.ConfigurationPath) == "{broken", "unreadable settings cannot be replaced by a blank editor");
// Settings that turn malformed after the editor loaded must refuse cleanly, never crash or replace them.
var corruptedUiStore = new ConfigurationStore(Path.Combine(testRoot, "corrupted-after-open-editor"));
var corruptedUiEditor = new ConfigurationEditor(corruptedUiStore);
corruptedUiEditor.Commit(_ => configuration);
corruptedUiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = null } });
var corruptedSnapshot = corruptedUiEditor.Current; int corruptedUndoCount = corruptedUiEditor.UndoCount;
File.WriteAllText(corruptedUiStore.ConfigurationPath, "{broken");
string? corruptedCommitCode = null, corruptedUndoCode = null;
try { corruptedUiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = null } }); } catch (BeamKeepException ex) { corruptedCommitCode = ex.Code; }
Check(corruptedCommitCode == "CONFIGURATION_UNREADABLE" && corruptedUiEditor.Current == corruptedSnapshot && corruptedUiEditor.UndoCount == corruptedUndoCount && File.ReadAllText(corruptedUiStore.ConfigurationPath) == "{broken", "settings that become unreadable after opening refuse a commit without replacement");
try { corruptedUiEditor.Undo(); } catch (BeamKeepException ex) { corruptedUndoCode = ex.Code; }
Check(corruptedUndoCode == "CONFIGURATION_UNREADABLE" && corruptedUiEditor.Current == corruptedSnapshot && corruptedUiEditor.UndoCount == corruptedUndoCount && File.ReadAllText(corruptedUiStore.ConfigurationPath) == "{broken", "settings that become unreadable after opening refuse an undo without replacement");
// Valid JSON that no longer passes validation is a disk problem, not an error in the user's edit.
var invalidOnDiskStore = new ConfigurationStore(Path.Combine(testRoot, "invalid-after-open-editor"));
var invalidOnDiskEditor = new ConfigurationEditor(invalidOnDiskStore);
invalidOnDiskEditor.Commit(_ => configuration);
var invalidOnDiskBytes = System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(invalidOnDiskStore.ConfigurationPath).Replace("\"defaultDestinationId\": null", "\"defaultDestinationId\": \"missing\""));
File.WriteAllBytes(invalidOnDiskStore.ConfigurationPath, invalidOnDiskBytes);
string? invalidOnDiskCode = null;
try { invalidOnDiskEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = null } }); } catch (BeamKeepException ex) { invalidOnDiskCode = ex.Code; }
Check(invalidOnDiskCode == "CONFIGURATION_UNREADABLE" && File.ReadAllBytes(invalidOnDiskStore.ConfigurationPath).SequenceEqual(invalidOnDiskBytes),
    "settings that become invalid after opening refuse a commit as unreadable without replacement");
// Precedence: a bad edit is reported as the edit's fault even when the saved file is also broken.
var badEditSnapshot = corruptedUiEditor.Current; string? badEditCode = null;
try { corruptedUiEditor.Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = "absent" } }); } catch (BeamKeepException ex) { badEditCode = ex.Code; }
Check(badEditCode == "INVALID_CONFIGURATION" && corruptedUiEditor.Current == badEditSnapshot && File.ReadAllText(corruptedUiStore.ConfigurationPath) == "{broken",
    "an invalid edit is reported as invalid even when saved settings are unreadable");
var firstUiStore = new ConfigurationStore(Path.Combine(testRoot, "first-ui-editor"));
var firstUiEditor = new ConfigurationEditor(firstUiStore); firstUiEditor.Commit(_ => configuration);
Check(firstUiEditor.CanSave && firstUiStore.Load().Routing.Destinations.Count == 1, "a first-use editor can safely create its initial settings");
// Recovery evidence is historical and never depends on editable Markdown markers.
var recoveryStore = new ConfigurationStore(Path.Combine(testRoot, "recovery-state"));
var recoveryLocation = location with { DestinationId = "recovery" };
var recoveryConfiguration = new WindowsConfiguration(new(1, 1,
    [new("recovery", "Recovery", "markdown", "append"), new("other", "Other", "markdown", "append")], [], "recovery"),
    [recoveryLocation, recoveryLocation with { DestinationId = "other" }]);
recoveryStore.Save(recoveryConfiguration);
var recoverySession = new NativeSession(recoveryStore);
var recoveredCapture = capture with { OperationId = Guid.NewGuid(), PageUrl = "https://recovery.example/article", Title = "TITLE-PRIVACY-CANARY" };
var recoveredRequest = new NativeRequest(1, Guid.NewGuid(), "capture", recoveredCapture);
Check(recoverySession.Handle(recoveredRequest).Status == "confirmed", "journal confirms grouped delivery");
var recoveryFile = Path.Combine(vault, "Research", $"source-v1-{SourceIdentity.FromUrl(recoveredCapture.PageUrl).Key}.md");
File.WriteAllBytes(recoveryFile, ManagedNoteFormat.Start(SourceIdentity.FromUrl(recoveredCapture.PageUrl).Key));
var strippedBytes = File.ReadAllBytes(recoveryFile);
Check(recoverySession.Handle(recoveredRequest).Status == "confirmed" && File.ReadAllBytes(recoveryFile).SequenceEqual(strippedBytes), "removing a note operation marker cannot cause duplicate delivery");
Check(recoverySession.Handle(recoveredRequest with { Capture = recoveredCapture with { Text = "different" } }).ErrorCode == "OPERATION_ID_REUSED", "same ID with changed content rejected");
Check(recoverySession.Handle(recoveredRequest with { Capture = recoveredCapture with { PageUrl = "https://different.example/" } }).ErrorCode == "OPERATION_ID_REUSED", "same ID with changed source rejected");
Check(recoverySession.Handle(recoveredRequest with { DestinationId = "other" }).ErrorCode == "OPERATION_ID_REUSED", "same ID cannot deliver to another configured destination");
var journalDirectory = Path.Combine(recoveryStore.DataDirectory, "operations-v1");
var journalTexts = string.Join("\n", Directory.GetFiles(journalDirectory, "*.jsonl").Select(File.ReadAllText));
Check(!journalTexts.Contains("CANARY") && !journalTexts.Contains("recovery.example") && !journalTexts.Contains(vault), "journal contains no capture, title, URL or note path canaries");
// Golden journal record shape (redesign Phase 1). Member names and order feed the MAC
// inputs, so they are frozen; this pins them without depending on the per-user key.
static string[] Members(JsonElement e) => e.EnumerateObject().Select(p => p.Name).ToArray();
static bool IsMac(JsonElement e) => e.ValueKind == JsonValueKind.String && e.GetString() is { Length: 64 } m && m.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F');
int journalRecordsChecked = 0, journalTerminalsChecked = 0; bool journalShapeOk = true;
foreach (var recordFile in Directory.GetFiles(journalDirectory, "*.jsonl"))
{
    // Shape changes must fail the named check below, not abort the harness.
    try
    {
        var recordLines = File.ReadAllText(recordFile).Split('\n');
        journalShapeOk &= recordLines.Length is 2 or 3 && recordLines[^1] == "";
        using var intentLine = JsonDocument.Parse(recordLines[0]);
        journalShapeOk &= Members(intentLine.RootElement).SequenceEqual(["data", "mac"]) && IsMac(intentLine.RootElement.GetProperty("mac"))
            && Members(intentLine.RootElement.GetProperty("data")).SequenceEqual(["journalVersion", "operationId", "fingerprint", "destinationId", "configRevision", "mode", "startedAtUtc"])
            && intentLine.RootElement.GetProperty("data").GetProperty("journalVersion").GetInt32() == 1;
        journalRecordsChecked++;
        if (recordLines.Length == 3)
        {
            using var terminalLine = JsonDocument.Parse(recordLines[1]);
            journalShapeOk &= Members(terminalLine.RootElement).SequenceEqual(["data", "mac"]) && IsMac(terminalLine.RootElement.GetProperty("mac"))
                && Members(terminalLine.RootElement.GetProperty("data")).SequenceEqual(["status", "errorCode", "verifiedAtUtc"]);
            journalTerminalsChecked++;
        }
    }
    catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { journalShapeOk = false; }
}
Check(journalShapeOk && journalRecordsChecked > 0 && journalTerminalsChecked > 0, "golden journal record members and order are stable");
// Registry coverage (redesign Phase 1): characterize today's scattered mode and adapter tables.
Check(WriteModes.Options.Select(o => o.Id).Order(StringComparer.Ordinal).SequenceEqual(["append", "append-existing", "create"])
    && WriteModes.Create == "create" && WriteModes.GroupBySource == "append" && WriteModes.ExistingNote == "append-existing"
    && WriteModes.Options.All(o => !string.IsNullOrWhiteSpace(o.Label) && !string.IsNullOrWhiteSpace(o.Description) && !string.IsNullOrWhiteSpace(o.Detail))
    && WriteModes.Options.Select(o => o.Label).Distinct().Count() == WriteModes.Options.Count, "every stored write mode ID is frozen and has complete presentation");
bool everyModeValidates = true;
foreach (var mode in WriteModes.Options.Select(o => o.Id))
{
    var modeConfiguration = new WindowsConfiguration(new(1, 1, [new("m", "Mode", "markdown", mode)], [], null),
        [new DestinationLocation("m", "C:/Vault", "Research", "root", "folder", mode == WriteModes.ExistingNote ? "Inbox.md" : null)]);
    try { ConfigurationStore.Validate(modeConfiguration); } catch (BeamKeepException) { everyModeValidates = false; }
}
Check(everyModeValidates, "every write mode is accepted by configuration validation");
bool unknownModeRefused = false;
try { ConfigurationStore.Validate(new WindowsConfiguration(new(1, 1, [new("m", "Mode", "markdown", "overwrite")], [], null), [new DestinationLocation("m", "C:/Vault", "Research", "root", "folder")])); }
catch (BeamKeepException ex) { unknownModeRefused = ex.Code == "INVALID_CONFIGURATION"; }
Check(unknownModeRefused && LocalMarkdownAdapter.Deliver(new("m", "Mode", "markdown", "overwrite"), location, capture).ErrorCode == "UNSUPPORTED_WRITE_MODE",
    "unknown write mode is refused by validation and the adapter");
Check(LocalMarkdownAdapter.Id == "markdown" && LocalMarkdownAdapter.Supports("markdown") && LocalMarkdownAdapter.Supports("obsidian") && !LocalMarkdownAdapter.Supports("Markdown")
    && new DestinationProfile("d", "D").AdapterId == LocalMarkdownAdapter.Id && new DestinationProfile("d", "D").Mode == WriteModes.Create
    && LocalMarkdownAdapter.Deliver(new("m", "Mode", "remote"), location, capture).ErrorCode == "UNSUPPORTED_ADAPTER",
    "adapter registry accepts exactly the stored markdown ID and its alias");
// Settings message table (redesign Phase 2): golden wording per code, moved verbatim from the window.
var messageGolden = new (string Actual, string Expected)[]
{
    (SettingsMessages.SaveRefused(ErrorCodes.ConfigurationChanged, true), "Another settings window saved first. Reload settings, then apply your change again. Nothing was overwritten."),
    (SettingsMessages.SaveRefused(ErrorCodes.ConfigurationUnreadable, true), "Saved settings changed and can no longer be read. Nothing was overwritten. Reload settings or see Help and recovery."),
    (SettingsMessages.SaveRefused(ErrorCodes.ConfigurationBusy, true), "Another window is saving. Wait briefly, then try again."),
    (SettingsMessages.SaveRefused(ErrorCodes.ConfigurationTooLarge, true), "These settings are too large. Shorten names or reduce rules before trying again."),
    (SettingsMessages.SaveRefused(ErrorCodes.InvalidConfiguration, true), "Check names and domains. You can have up to 100 destinations and 1,000 rules."),
    (SettingsMessages.SaveRefused(ErrorCodes.InvalidConfiguration, false), "Saving is disabled until valid settings can be loaded. See Help and recovery."),
    (SettingsMessages.SaveRefused(ErrorCodes.JournalBusy, true), "Settings could not be saved. Check local folder access and available disk space. Your last saved settings remain active."),
    (SettingsMessages.SaveFailed, "Settings could not be saved. Your last saved settings remain active. Check folder access and available disk space."),
    (SettingsMessages.UndoRefused(ErrorCodes.ConfigurationChanged), "Another window saved first. Reload settings before changing anything. Nothing was overwritten."),
    (SettingsMessages.UndoRefused(ErrorCodes.ConfigurationUnreadable), "Saved settings changed and can no longer be read. Nothing was overwritten. Reload settings or see Help and recovery."),
    (SettingsMessages.UndoRefused(ErrorCodes.NoUndo), "The change could not be undone. Current settings and notes were preserved."),
    (SettingsMessages.UndoRefused(null), "The change could not be undone. Current settings and notes were preserved."),
    (SettingsMessages.DestinationCheckRefused(ErrorCodes.DestinationBusy), "The note is busy. Wait for your editor to finish saving, then check again."),
    (SettingsMessages.DestinationCheckRefused(ErrorCodes.InvalidNoteEncoding), "The note is not UTF-8 text. Save a UTF-8 copy and choose it again."),
    (SettingsMessages.DestinationCheckRefused(ErrorCodes.NoteTooLarge), "The note exceeds 16 MiB. Choose a smaller note."),
    (SettingsMessages.DestinationCheckRefused(ErrorCodes.UnsafeDestination), "The destination is unavailable or unsupported. Check that it exists and is a normal local folder or note."),
    (SettingsMessages.DestinationCheckFailed, "The destination could not be checked. Check its location and permissions, then try again."),
    (SettingsMessages.DestinationAuthorizationRefused(ErrorCodes.InvalidNoteEncoding), "This note is not UTF-8 text. Save a UTF-8 Markdown copy, then choose it again. Nothing was changed."),
    (SettingsMessages.DestinationAuthorizationRefused(ErrorCodes.NoteTooLarge), "This note exceeds 16 MiB. Choose a smaller note. Nothing was changed."),
    (SettingsMessages.DestinationAuthorizationRefused(ErrorCodes.DestinationBusy), "The note is busy. Wait for your editor to finish saving, then choose it again."),
    (SettingsMessages.DestinationAuthorizationRefused(ErrorCodes.UnsafeDestination), "Choose an existing local NTFS folder or UTF-8 .md note inside the vault, without links or cloud placeholders. Check local permissions."),
    (SettingsMessages.DestinationAuthorizationFailed, "This destination could not be authorized. Check its location and local permissions, then choose it again."),
};
Check(messageGolden.All(m => m.Actual == m.Expected), "settings message table keeps the exact wording for each code");
Check(ErrorCodes.All.All(code => new[] { SettingsMessages.SaveRefused(code, true), SettingsMessages.SaveRefused(code, false), SettingsMessages.UndoRefused(code),
        SettingsMessages.DestinationCheckRefused(code), SettingsMessages.DestinationAuthorizationRefused(code) }
    .All(text => !string.IsNullOrWhiteSpace(text) && !ErrorCodes.All.Any(text.Contains) && !text.Contains('\\') && !text.Contains('/')
        && !text.Contains("://") && !System.Text.RegularExpressions.Regex.IsMatch(text, "[A-Za-z]:[^ ]"))),
    "every catalog code has fixed settings text that names no code, path or URL");
// Phase 3 characterization: both configuration validators stay (defense in depth); pin where
// they agree and where the store is stricter, so sharing rule primitives can be shown equivalent.
static WindowsConfiguration WithLocations(AppConfiguration routing) => new(routing,
    routing.Destinations.Select(d => new DestinationLocation(d.Id, "C:/Vault", "Research", "root", "folder")).ToArray());
var validRouting = new AppConfiguration(1, 1, [new("research", "Research")], [new("example", "example.com", true, "research")], null);
// Every case differs from validRouting in exactly one rule's input: the store reports a single
// code for every refusal, so a case is only attributable to its rule if nothing else changed.
var validatorCorpus = new (string Name, AppConfiguration Routing)[]
{
    ("valid", validRouting),
    ("schema version 2", validRouting with { SchemaVersion = 2 }),
    ("revision 0", validRouting with { Revision = 0 }),
    ("duplicate destination", validRouting with { Destinations = [new("research", "Research"), new("research", "Other")] }),
    ("empty label", validRouting with { Destinations = [new("research", " ")] }),
    ("invalid rule host", validRouting with { Rules = [new("example", "a b", true, "research")] }),
    ("rule to missing destination", validRouting with { Rules = [new("example", "example.com", true, "absent")] }),
    ("duplicate rule id", validRouting with { Rules = [new("example", "example.com", true, "research"), new("example", "other.example", true, "research")] }),
    ("empty rule id", validRouting with { Rules = [new(" ", "example.com", true, "research")] }),
    ("missing default", validRouting with { DefaultDestinationId = "absent" }),
    ("unsupported adapter", validRouting with { Destinations = [new("research", "Research", "remote")] }),
    ("unsupported mode", validRouting with { Destinations = [new("research", "Research", "markdown", "overwrite")] }),
    ("label too long", validRouting with { Destinations = [new("research", new string('l', Limits.MaxDestinationLabelChars + 1))] }),
    ("too many destinations", validRouting with { Destinations = Enumerable.Range(0, Limits.MaxDestinations + 1).Select(i => new DestinationProfile(i == 0 ? "research" : $"d{i}", "D")).ToArray() }),
    ("too many rules", validRouting with { Rules = Enumerable.Range(0, Limits.MaxRules + 1).Select(i => new RoutingRule(i == 0 ? "example" : $"r{i}", i == 0 ? "example.com" : $"h{i}.example", true, "research")).ToArray() }),
    ("destination id too long", validRouting with { Destinations = [new(new string('i', Limits.MaxDestinationIdChars + 1), "Research")], Rules = [new("example", "example.com", true, new string('i', Limits.MaxDestinationIdChars + 1))] }),
    ("null rule list", validRouting with { Rules = null! }),
    ("null rule entry", validRouting with { Rules = [null!] }),
    ("null destination id", validRouting with { Destinations = [new(null!, "Research")], Rules = [] }),
    ("null adapter", validRouting with { Destinations = [new("research", "Research", null!)] }),
    ("null rule destination", validRouting with { Rules = [new("example", "example.com", true, null!)] }),
};
var validatorActual = string.Join("\n", validatorCorpus.Select(c =>
{
    string store, routed;
    try { ConfigurationStore.Validate(WithLocations(c.Routing)); store = "ok"; } catch (BeamKeepException ex) { store = ex.Code; } catch (Exception ex) { store = "THROWS " + ex.GetType().Name; }
    try { var route = RoutingEngine.Resolve(capture, c.Routing); routed = $"{route.Status}|{route.ErrorCode ?? "-"}"; } catch (Exception ex) { routed = "THROWS " + ex.GetType().Name; }
    return $"{c.Name}|{store}|{routed}";
}));
const string validatorGolden =
    "valid|ok|Resolved|-\n" +
    "schema version 2|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "revision 0|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "duplicate destination|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "empty label|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "invalid rule host|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "rule to missing destination|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "duplicate rule id|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "empty rule id|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "missing default|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "unsupported adapter|INVALID_CONFIGURATION|Resolved|-\n" +
    "unsupported mode|INVALID_CONFIGURATION|Resolved|-\n" +
    "label too long|INVALID_CONFIGURATION|Resolved|-\n" +
    "too many destinations|INVALID_CONFIGURATION|Resolved|-\n" +
    "too many rules|INVALID_CONFIGURATION|Resolved|-\n" +
    "destination id too long|INVALID_CONFIGURATION|Resolved|-\n" +
    "null rule list|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "null rule entry|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "null destination id|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "null adapter|INVALID_CONFIGURATION|Rejected|invalid_configuration\n" +
    "null rule destination|INVALID_CONFIGURATION|Rejected|invalid_configuration";
if (validatorActual != validatorGolden) Console.Error.WriteLine("Validator corpus mismatch; actual:\n" + validatorActual);
Check(validatorActual == validatorGolden, "both configuration validators agree on shared rules and the store is stricter on adapter, mode and limits");
// Settings edits as pure commands (redesign Phase 5), tested without the window.
var cmdBase = WithLocations(new AppConfiguration(1, 1, [new("a", "A"), new("b", "B")],
    [new("ra", "a.example", true, "a"), new("rb", "b.example", false, "b"), new("rb2", "c.example", true, "b", Enabled: false)], "b"));
// Snapshots taken before any command runs, to prove no command changes its input.
var cmdRules = cmdBase.Routing.Rules.ToArray(); var cmdDestinations = cmdBase.Routing.Destinations.ToArray(); var cmdLocations = cmdBase.Locations.ToArray();
bool Untouched(IReadOnlyList<RoutingRule> rules, IReadOnlyList<DestinationProfile> destinations, IReadOnlyList<DestinationLocation> locations) =>
    rules.SequenceEqual(cmdRules) && destinations.SequenceEqual(cmdDestinations) && locations.SequenceEqual(cmdLocations);
var removedB = ConfigurationCommands.RemoveDestination(cmdBase, "b");
Check(removedB.Routing.Destinations.Select(d => d.Id).SequenceEqual(["a"]) && removedB.Routing.Rules.Select(r => r.Id).SequenceEqual(["ra"])
    && removedB.Routing.DefaultDestinationId is null && removedB.Locations.Select(l => l.DestinationId).SequenceEqual(["a"])
    && ConfigurationCommands.RemoveDestination(cmdBase, "a").Routing.DefaultDestinationId == "b",
    "removing a destination removes its rules, location and default only");
var cmdMoved = ConfigurationCommands.MoveRule(cmdBase, "rb", -1);
Check(cmdMoved.Routing.Rules.Select(r => r.Id).SequenceEqual(["rb", "ra", "rb2"])
    && ConfigurationCommands.MoveRule(cmdBase, "ra", -1) == cmdBase && ConfigurationCommands.MoveRule(cmdBase, "rb2", 1) == cmdBase
    && ConfigurationCommands.MoveRule(cmdBase, "absent", 1) == cmdBase,
    "moving a rule swaps it with its neighbour and leaves out-of-range moves unchanged");
var cmdEdited = ConfigurationCommands.SaveRule(cmdBase, new RoutingRule("rb2", "d.example", false, "a", Enabled: true), "rb2");
var cmdAdded = ConfigurationCommands.SaveRule(cmdBase, new RoutingRule("new", "e.example", false, "a"), null);
Check(cmdEdited.Routing.Rules[2] == new RoutingRule("rb2", "d.example", false, "a", Enabled: false) && cmdEdited.Routing.Rules.Count == 3
    && cmdAdded.Routing.Rules.Select(r => r.Id).SequenceEqual(["ra", "rb", "rb2", "new"]),
    "saving a rule appends a new one and edits an existing one in place, keeping its enabled state");
Check(ConfigurationCommands.SetRuleEnabled(cmdBase, "rb2", true).Routing.Rules[2].Enabled && !ConfigurationCommands.SetRuleEnabled(cmdBase, "ra", false).Routing.Rules[0].Enabled
    && ConfigurationCommands.RemoveRule(cmdBase, "rb").Routing.Rules.Select(r => r.Id).SequenceEqual(["ra", "rb2"])
    && ConfigurationCommands.SetDefault(cmdBase, "a").Routing.DefaultDestinationId == "a" && ConfigurationCommands.ClearDefault(cmdBase).Routing.DefaultDestinationId is null
    && ConfigurationCommands.AddDestination(cmdBase, new("c", "C"), new DestinationLocation("c", "C:/Vault", "C", "root", "folder")) is { } withC
    && withC.Routing.Destinations.Count == 3 && withC.Locations.Count == 3 && withC.Routing.Rules.Count == 3
    && cmdBase.Routing.DefaultDestinationId == "b" && Untouched(cmdBase.Routing.Rules, cmdBase.Routing.Destinations, cmdBase.Locations)
    && ConfigurationCommands.SetRuleEnabled(cmdBase, "rb2", true) is { } enabledRb2
    && enabledRb2.Routing.Rules.Take(2).SequenceEqual(cmdRules.Take(2)) && enabledRb2.Routing.Rules[2] == cmdRules[2] with { Enabled = true }
    && Untouched(cmdRules, enabledRb2.Routing.Destinations, enabledRb2.Locations)
    && Untouched(ConfigurationCommands.SetDefault(cmdBase, "a").Routing.Rules, ConfigurationCommands.SetDefault(cmdBase, "a").Routing.Destinations, ConfigurationCommands.SetDefault(cmdBase, "a").Locations)
    && Untouched(ConfigurationCommands.ClearDefault(cmdBase).Routing.Rules, ConfigurationCommands.ClearDefault(cmdBase).Routing.Destinations, ConfigurationCommands.ClearDefault(cmdBase).Locations)
    && ConfigurationCommands.RemoveRule(cmdBase, "rb") is { } withoutRb && Untouched(cmdRules, withoutRb.Routing.Destinations, withoutRb.Locations),
    "settings commands change only their target and never mutate the input configuration");
var statusRequest = new NativeRequest(1, Guid.NewGuid(), "status", OperationId: recoveredCapture.OperationId);
Check(recoverySession.Handle(statusRequest) is { Status: "confirmed", EvidenceScope: "localFilesystem", DestinationLabel: null }, "status returns original local evidence with no current destination label");
File.Move(recoveryStore.ConfigurationPath, recoveryStore.ConfigurationPath + ".temporarily-missing");
Check(recoverySession.Handle(statusRequest).Status == "confirmed", "receipt lookup works independently of current configuration");
File.Move(recoveryStore.ConfigurationPath + ".temporarily-missing", recoveryStore.ConfigurationPath);
Check(recoverySession.Handle(statusRequest with { Capture = recoveredCapture }).ErrorCode == "INVALID_MESSAGE", "status rejects capture content");
Check(recoverySession.Handle(statusRequest with { OperationId = Guid.Empty }).ErrorCode == "INVALID_MESSAGE", "status requires a nonempty operation ID");
Check(recoverySession.Handle(statusRequest with { OperationId = Guid.NewGuid() }).Status == "unknown", "missing receipt is uncertain rather than a known failed write");
var journalFile = Path.Combine(journalDirectory, $"{recoveredCapture.OperationId:N}.jsonl");
var validJournal = File.ReadAllBytes(journalFile);
string originalJournal = Encoding.UTF8.GetString(validJournal);
File.WriteAllText(journalFile, originalJournal.Replace("\"status\":\"confirmed\"", "\"status\":\"rejected\"", StringComparison.Ordinal));
Check(recoverySession.Handle(statusRequest).Status == "unknown", "tampered terminal evidence fails authentication");
File.WriteAllBytes(journalFile, validJournal[..^10]);
Check(recoverySession.Handle(statusRequest).Status == "unknown" && recoverySession.Handle(recoveredRequest).Status == "unknown" &&
    File.ReadAllBytes(recoveryFile).SequenceEqual(strippedBytes), "torn terminal record never authorizes a retry");
File.WriteAllBytes(journalFile, validJournal);
File.Move(Path.Combine(journalDirectory, "key.dpapi"), Path.Combine(journalDirectory, "key.saved"));
Check(recoverySession.Handle(statusRequest).Status == "unknown" && !File.Exists(Path.Combine(journalDirectory, "key.dpapi")), "status is read-only when its protected key is missing");
File.Move(Path.Combine(journalDirectory, "key.saved"), Path.Combine(journalDirectory, "key.dpapi"));
recoveryConfiguration = recoveryConfiguration with { Routing = recoveryConfiguration.Routing with { Revision = 2,
    Destinations = [new("recovery", "Renamed", "markdown", "create")], DefaultDestinationId = "recovery" }, Locations = [recoveryLocation] };
recoveryStore.Save(recoveryConfiguration);
Check(recoverySession.Handle(recoveredRequest) is { Status: "confirmed", DestinationLabel: null } &&
    !File.Exists(Path.Combine(vault, "Research", $"capture-{recoveredCapture.OperationId:N}.md")), "changing the configured mode cannot replay a completed operation");
foreach (var phase in new[] { "intent", "written", "terminal" })
{
    Guid op = Guid.NewGuid();
    var processInfo = new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "BeamKeep.Windows.Tests.exe"))
    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in new[] { "--journal-crash-probe", recoveryStore.DataDirectory, op.ToString(), phase }) processInfo.ArgumentList.Add(argument);
    using var child = System.Diagnostics.Process.Start(processInfo) ?? throw new Exception("Crash probe did not start.");
    string? ready = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
    if (ready != "READY") throw new Exception("Crash probe failed before stage: " + phase);
    child.Kill(); await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));
    var crashStatus = recoverySession.Handle(new(1, Guid.NewGuid(), "status", OperationId: op));
    Check(crashStatus.Status is "confirmed" or "unknown", "immediate killed-writer lookup never claims a known failure");
    // Windows can briefly keep the killed writer's exclusive file object busy.
    // Poll only STATUS, never the delivery, to assert the quiescent receipt.
    for (int attempt = 0; attempt < 50 && crashStatus.ErrorCode == "JOURNAL_UNAVAILABLE"; attempt++)
    {
        await Task.Delay(100);
        crashStatus = recoverySession.Handle(new(1, Guid.NewGuid(), "status", OperationId: op));
    }
    var crashCapture = new CapturePayload(op, op.ToString("N"), "https://crash.example/", null, "Crash probe", DateTimeOffset.Parse("2026-10-03T12:00:00Z"));
    string crashFile = Path.Combine(vault, "Research", $"capture-{op:N}.md");
    var before = File.Exists(crashFile) ? File.ReadAllBytes(crashFile) : null;
    Check(crashStatus.Status == (phase == "terminal" ? "confirmed" : "unknown"), "actual process kill after " + phase + " has correct receipt semantics (" + crashStatus.ErrorCode + ")");
    Check(recoverySession.Handle(new(1, Guid.NewGuid(), "capture", crashCapture)).Status == crashStatus.Status &&
        (before is null ? !File.Exists(crashFile) : File.ReadAllBytes(crashFile).SequenceEqual(before)), "actual process kill after " + phase + " never duplicates delivery");
}
var lostResponseCapture = capture with { OperationId = Guid.NewGuid() };
byte[] lostMessage = JsonSerializer.SerializeToUtf8Bytes(new NativeRequest(1, Guid.NewGuid(), "capture", lostResponseCapture), ConfigurationStore.JsonOptions);
using (var input = new MemoryStream())
using (var output = new LostResponseStream())
{
    byte[] prefix = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(prefix, (uint)lostMessage.Length);
    input.Write(prefix); input.Write(lostMessage); input.Position = 0;
    bool lost = false;
    try { await recoverySession.RunAsync(input, output); } catch (IOException) { lost = true; }
    Check(lost && recoverySession.Handle(new(1, Guid.NewGuid(), "status", OperationId: lostResponseCapture.OperationId)).Status == "confirmed", "native response transport loss retains verified local evidence");
}
// Win32 strips a trailing dot, so "dotted." is guarded as "dotted"; the journal must not
// then open a literal "dotted." directory that the guard never checked.
var dottedData = Path.Combine(testRoot, "dotted");
Directory.CreateDirectory(dottedData);
Directory.CreateDirectory(@"\\?\" + dottedData + @".\operations-v1");
try { using var dottedDelivery = new OperationJournal(dottedData + ".").Begin(capture with { OperationId = Guid.NewGuid() }, configuration.Routing.Destinations[0], 1); }
catch (Exception ex) when (ex is BeamKeepException or IOException or UnauthorizedAccessException) { }
Check(!Directory.EnumerateFileSystemEntries(@"\\?\" + dottedData + @".\operations-v1").Any(), "journal never writes through a non-canonical data directory");
// Journal v2 compaction (risk K17). The shipped host only reads segments; tests compact.
var compactRoot = Path.Combine(testRoot, "compact-state");
Directory.CreateDirectory(compactRoot);
var compactJournal = new OperationJournal(compactRoot);
var compactDestination = configuration.Routing.Destinations[0];
var compactOps = new List<(CapturePayload Capture, LocalWriteResult Result)>();
LocalWriteResult[] compactOutcomes = [new("confirmed", null), new("rejected", "DESTINATION_BUSY"), new("unknown", "DELIVERY_INTERRUPTED"), new("partial", "UNSAFE_DESTINATION")];
(CapturePayload, LocalWriteResult) Journaled(LocalWriteResult outcome)
{
    var op = capture with { OperationId = Guid.NewGuid() };
    using var delivery = compactJournal.Begin(op, compactDestination, 1);
    return (op, delivery.Complete(outcome));
}
for (int i = 0; i < 24; i++) compactOps.Add(Journaled(compactOutcomes[i % 4]));
var compactInterrupted = capture with { OperationId = Guid.NewGuid() };
compactJournal.Begin(compactInterrupted, compactDestination, 1).Dispose();
string compactOperations = Path.Combine(compactRoot, "operations-v1");
Dictionary<Guid, LocalWriteResult> CompactStatuses() =>
    compactOps.Select(x => x.Capture.OperationId).Append(compactInterrupted.OperationId).ToDictionary(id => id, compactJournal.Status);
bool SameStatuses(Dictionary<Guid, LocalWriteResult> before) => CompactStatuses().All(x => before[x.Key] == x.Value);
bool NoRedelivery(IEnumerable<(CapturePayload Capture, LocalWriteResult Result)> ops) =>
    ops.All(x => { using var again = compactJournal.Begin(x.Capture, compactDestination, 1); return again.Previous == x.Result; });
bool OnlyInterruptedLive() => Directory.GetFiles(compactOperations, "*.jsonl").Select(Path.GetFileNameWithoutExtension).SequenceEqual([compactInterrupted.OperationId.ToString("N")]);
var compactBefore = CompactStatuses();
Check(compactBefore[compactInterrupted.OperationId] is { Status: "unknown", ErrorCode: "OPERATION_INTERRUPTED" } &&
    compactJournal.Compact(10) == 10 && compactJournal.Compact(10) == 10 && compactJournal.Compact(10) == 4 && compactJournal.Compact(10) == 0,
    "compaction seals completed records in bounded batches");
Check(OnlyInterruptedLive(), "compaction leaves only the interrupted operation live");
Check(SameStatuses(compactBefore), "compaction preserves every operation status");
bool reuseRefused;
using (var reused = compactJournal.Begin(compactOps[0].Capture with { Text = "changed" }, compactDestination, 1))
    reuseRefused = reused.Previous is { Status: "rejected", ErrorCode: "OPERATION_ID_REUSED" };
Check(NoRedelivery(compactOps) && reuseRefused && OnlyInterruptedLive(), "compacted operations are never delivered again");
foreach (var step in new[] { "segment-written", "segment-renamed", "manifest-replaced", "live-record-deleted" })
{
    var fresh = Enumerable.Range(0, 3).Select(_ => Journaled(new("confirmed", null))).ToList();
    compactOps.AddRange(fresh);
    var before = CompactStatuses();
    bool stopped = false;
    OperationJournal.CompactionStep = s => { if (s == step) throw new IOException("Injected stop at " + s); };
    try { compactJournal.Compact(); } catch (IOException) { stopped = true; }
    finally { OperationJournal.CompactionStep = null; }
    bool intact = SameStatuses(before) && NoRedelivery(fresh);
    compactJournal.Compact();
    Check(stopped && intact && SameStatuses(before) && NoRedelivery(fresh) && OnlyInterruptedLive(),
        "compaction stopped after " + step + " keeps every status and replay protection");
}
{
    // Stop inside the very first compaction, before any manifest exists, in a data directory
    // deep enough that every journal and segment path exceeds MAX_PATH.
    var firstRoot = Path.Combine(testRoot, "compact-first");
    while (firstRoot.Length <= 260) firstRoot = Path.Combine(firstRoot, "nested-journal-folder");
    Directory.CreateDirectory(firstRoot);
    var firstJournal = new OperationJournal(firstRoot);
    var firstOps = Enumerable.Range(0, 3).Select(_ =>
    {
        var op = capture with { OperationId = Guid.NewGuid() };
        using var delivery = firstJournal.Begin(op, compactDestination, 1);
        return (Capture: op, Result: delivery.Complete(new("confirmed", null)));
    }).ToList();
    OperationJournal.CompactionStep = s => { if (s == "segment-renamed") throw new IOException("Injected stop"); };
    try { firstJournal.Compact(); } catch (IOException) { }
    finally { OperationJournal.CompactionStep = null; }
    bool failSafe = firstOps.All(x => firstJournal.Status(x.Capture.OperationId) is { Status: "unknown", ErrorCode: "JOURNAL_UNAVAILABLE" });
    // An unlisted segment is discarded only when every live copy is identical. Replace one live
    // record with a valid differing one (same key, other result): compaction must keep the segment.
    string firstOperations = Path.Combine(firstRoot, "operations-v1");
    var firstTwin = Path.Combine(testRoot, "compact-first-twin", "operations-v1");
    Directory.CreateDirectory(firstTwin);
    File.Copy(Path.Combine(firstOperations, "key.dpapi"), Path.Combine(firstTwin, "key.dpapi"));
    using (var twinDelivery = new OperationJournal(Path.GetDirectoryName(firstTwin)!).Begin(firstOps[0].Capture, compactDestination, 1))
        twinDelivery.Complete(new("rejected", "DESTINATION_BUSY"));
    string firstLive = Path.Combine(firstOperations, $"{firstOps[0].Capture.OperationId:N}.jsonl");
    var originalLive = File.ReadAllBytes(firstLive);
    File.Copy(Path.Combine(firstTwin, $"{firstOps[0].Capture.OperationId:N}.jsonl"), firstLive, overwrite: true);
    bool differingRefused = false;
    try { firstJournal.Compact(); } catch (BeamKeepException ex) { differingRefused = ex.Code == "JOURNAL_UNAVAILABLE"; }
    bool unlistedKept = File.Exists(Path.Combine(firstOperations, "segments", "seg-000001.jsonl"));
    File.WriteAllBytes(firstLive, originalLive);
    Check(differingRefused && unlistedKept, "unlisted segment is kept when a live copy differs");
    bool recovered = firstJournal.Compact() == 3 && firstOps.All(x => firstJournal.Status(x.Capture.OperationId) == x.Result) &&
        firstOps.All(x => { using var again = firstJournal.Begin(x.Capture, compactDestination, 1); return again.Previous == x.Result; });
    Check(failSafe && recovered, "first compaction stopped before its manifest fails safe, then recovers");
    Check(firstOperations.Length > 260, "compaction works in a data directory beyond MAX_PATH");
}
string compactSegments = Path.Combine(compactOperations, "segments");
string firstSegment = Path.Combine(compactSegments, "seg-000001.jsonl"), compactManifest = Path.Combine(compactSegments, "MANIFEST.json");
var probeOperation = compactOps[0];
var beforeTampering = CompactStatuses();
bool UnavailableWhile(Action tamper, Action restore)
{
    tamper();
    try
    {
        var newcomer = capture with { OperationId = Guid.NewGuid() };
        bool refused;
        using (var attempt = compactJournal.Begin(newcomer, compactDestination, 1)) refused = attempt.Previous is { Status: "unknown", ErrorCode: "JOURNAL_UNAVAILABLE" };
        return refused && compactJournal.Status(probeOperation.Capture.OperationId) is { Status: "unknown", ErrorCode: "JOURNAL_UNAVAILABLE" } &&
            !File.Exists(Path.Combine(compactOperations, $"{newcomer.OperationId:N}.jsonl"));
    }
    finally { restore(); }
}
var segmentBytes = File.ReadAllBytes(firstSegment); var editedSegment = segmentBytes.ToArray(); editedSegment[10] ^= 1;
Check(UnavailableWhile(() => File.WriteAllBytes(firstSegment, editedSegment), () => File.WriteAllBytes(firstSegment, segmentBytes)),
    "edited segment makes the journal unknown and refuses new delivery");
var manifestText = File.ReadAllText(compactManifest);
Check(UnavailableWhile(() => File.WriteAllText(compactManifest, manifestText.Replace("\"records\":10", "\"records\":11")), () => File.WriteAllText(compactManifest, manifestText)),
    "edited segment manifest makes the journal unknown and refuses new delivery");
Check(UnavailableWhile(() => File.Move(firstSegment, firstSegment + ".away"), () => File.Move(firstSegment + ".away", firstSegment)),
    "missing segment makes the journal unknown and refuses new delivery");
// Hidden outside segments\, so no unexplained file there masks how missing manifests are handled.
string hiddenManifest = Path.Combine(compactRoot, "MANIFEST.hidden");
Check(UnavailableWhile(() => File.Move(compactManifest, hiddenManifest), () => File.Move(hiddenManifest, compactManifest)),
    "missing segment manifest makes the journal unknown and refuses new delivery");
string strayFuture = Path.Combine(compactSegments, "seg-000099.jsonl");
Check(UnavailableWhile(() => File.Copy(firstSegment, strayFuture), () => File.Delete(strayFuture)),
    "unlisted segment beyond the next one makes the journal unknown and refuses new delivery");
string secondSegment = Path.Combine(compactSegments, "seg-000002.jsonl");
Check(UnavailableWhile(() => { File.Move(firstSegment, firstSegment + ".swap"); File.Move(secondSegment, firstSegment); File.Move(firstSegment + ".swap", secondSegment); },
    () => { File.Move(secondSegment, secondSegment + ".swap"); File.Move(firstSegment, secondSegment); File.Move(secondSegment + ".swap", firstSegment); }),
    "swapped segments make the journal unknown and refuse new delivery");
int sealedFiles = Directory.GetFiles(compactSegments, "seg-*").Length;
File.Move(compactManifest, hiddenManifest);
bool compactionRefused = false;
try { compactJournal.Compact(); } catch (BeamKeepException ex) { compactionRefused = ex.Code == "JOURNAL_UNAVAILABLE"; }
bool sealedKept = Directory.GetFiles(compactSegments, "seg-*").Length == sealedFiles;
File.Move(hiddenManifest, compactManifest);
Check(compactionRefused && sealedKept, "compaction never discards segments whose manifest is missing");
File.Move(firstSegment, Path.Combine(compactSegments, "SEG-000001.JSONL"));
compactJournal.Compact();
bool listedKept = File.Exists(Path.Combine(compactSegments, "SEG-000001.JSONL"));
File.Move(Path.Combine(compactSegments, "SEG-000001.JSONL"), firstSegment);
Check(listedKept && SameStatuses(beforeTampering), "compaction never deletes a listed segment whatever its name case");
// A valid live record that differs from its sealed copy (same key, other result) is unknown.
var twinOperations = Path.Combine(testRoot, "compact-twin", "operations-v1");
Directory.CreateDirectory(twinOperations);
File.Copy(Path.Combine(compactOperations, "key.dpapi"), Path.Combine(twinOperations, "key.dpapi"));
var sealedTarget = compactOps[0];
using (var twinDelivery = new OperationJournal(Path.Combine(testRoot, "compact-twin")).Begin(sealedTarget.Capture, compactDestination, 1))
    twinDelivery.Complete(new("rejected", "DESTINATION_BUSY"));
string differingLive = Path.Combine(compactOperations, $"{sealedTarget.Capture.OperationId:N}.jsonl");
File.Copy(Path.Combine(twinOperations, $"{sealedTarget.Capture.OperationId:N}.jsonl"), differingLive);
bool differingUnknown;
using (var again = compactJournal.Begin(sealedTarget.Capture, compactDestination, 1)) differingUnknown = again.Previous is { Status: "unknown", ErrorCode: "JOURNAL_UNAVAILABLE" };
var differingStatus = compactJournal.Status(sealedTarget.Capture.OperationId);
compactJournal.Compact();
bool differingKept = File.Exists(differingLive);
File.Delete(differingLive);
Check(differingUnknown && differingStatus is { Status: "unknown", ErrorCode: "JOURNAL_UNAVAILABLE" } && differingKept &&
    compactJournal.Status(sealedTarget.Capture.OperationId) == sealedTarget.Result, "live record that differs from its sealed copy is unknown and never discarded");
Check(SameStatuses(beforeTampering) && NoRedelivery(compactOps), "restored segments verify again after tampering");
File.Delete(Path.Combine(compactOperations, $"{compactInterrupted.OperationId:N}.jsonl"));
File.Move(Path.Combine(compactOperations, "key.dpapi"), Path.Combine(compactRoot, "key.away"));
bool keyNotRegenerated = false;
try { compactJournal.Begin(capture with { OperationId = Guid.NewGuid() }, compactDestination, 1).Dispose(); }
catch (BeamKeepException ex) { keyNotRegenerated = ex.Code == "JOURNAL_UNAVAILABLE"; }
Check(keyNotRegenerated && !File.Exists(Path.Combine(compactOperations, "key.dpapi")), "missing key is never regenerated for a compacted journal");
File.Move(Path.Combine(compactRoot, "key.away"), Path.Combine(compactOperations, "key.dpapi"));
Check(new[] { store, markdownStore, existingStore, recoveryStore }.All(s => !Directory.Exists(Path.Combine(s.DataDirectory, "operations-v1", "segments"))),
    "shipped native sessions never compact the journal");
// Compaction design §7: real process kills and a cross-process race, each in its own data directory.
// After any interruption an operation reads as its prior result or unknown, never "not found".
System.Diagnostics.Process StartJournalProbe(params string[] arguments)
{
    var info = new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "BeamKeep.Windows.Tests.exe"))
    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    return System.Diagnostics.Process.Start(info) ?? throw new Exception("Journal probe did not start.");
}
bool PriorOrUnknown(LocalWriteResult actual, LocalWriteResult prior) => actual == prior || actual is { Status: "unknown", ErrorCode: "JOURNAL_UNAVAILABLE" };
{
    var killRoot = Path.Combine(testRoot, "compact-kill");
    Directory.CreateDirectory(killRoot);
    var killJournal = new OperationJournal(killRoot);
    var killOps = new List<(CapturePayload Capture, LocalWriteResult Result)>();
    void KillJournaled()
    {
        for (int i = 0; i < 4; i++)
        {
            var op = capture with { OperationId = Guid.NewGuid() };
            using var delivery = killJournal.Begin(op, compactDestination, 1);
            killOps.Add((op, delivery.Complete(compactOutcomes[i])));
        }
    }
    KillJournaled();
    killJournal.Compact();
    foreach (var step in new[] { "segment-written", "segment-renamed", "manifest-replaced", "live-record-deleted" })
    {
        KillJournaled();
        using var child = StartJournalProbe("--journal-compact-kill-probe", killRoot, step);
        string? ready;
        try { ready = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30)); }
        finally { child.Kill(); await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20)); }
        bool failSafe = ready == "READY" && killOps.All(x => PriorOrUnknown(killJournal.Status(x.Capture.OperationId), x.Result));
        Check(failSafe, "actual process kill during compaction after " + step + " fails safe");
        // Windows can briefly keep the killed process's file objects busy; recovery retries only compaction.
        for (int attempt = 0; ; attempt++)
        {
            try { killJournal.Compact(); break; }
            catch (IOException) when (attempt < 50) { await Task.Delay(100); }
        }
        bool exact = killOps.All(x => killJournal.Status(x.Capture.OperationId) == x.Result) &&
            killOps.All(x => { using var again = killJournal.Begin(x.Capture, compactDestination, 1); return again.Previous == x.Result; }) &&
            !Directory.EnumerateFiles(Path.Combine(killRoot, "operations-v1"), "*.jsonl").Any();
        Check(exact, "actual process kill during compaction after " + step + " recovers every status without redelivery");
    }
}
{
    var raceRoot = Path.Combine(testRoot, "compact-race");
    Directory.CreateDirectory(raceRoot);
    var raceJournal = new OperationJournal(raceRoot);
    var raceOps = new List<(CapturePayload Capture, LocalWriteResult Result)>();
    int raceAttempts = 0, raceDeliveryBusy = 0;
    bool raceStatusesSafe = true, raceReplaysExact = true;
    void RaceDeliver(LocalWriteResult outcome)
    {
        var op = capture with { OperationId = Guid.NewGuid() };
        raceAttempts++;
        try
        {
            using var delivery = raceJournal.Begin(op, compactDestination, 1);
            if (delivery.Previous is not null) { raceReplaysExact = false; return; }
            raceOps.Add((op, delivery.Complete(outcome)));
        }
        catch (BeamKeepException ex) when (ex.Code == "JOURNAL_BUSY") { raceDeliveryBusy++; }
    }
    for (int i = 0; i < 12; i++) RaceDeliver(compactOutcomes[i % 4]);
    string stopFile = Path.Combine(testRoot, "compact-race.stop");
    using var child = StartJournalProbe("--journal-compact-race-probe", raceRoot, stopFile);
    string? done = null;
    try
    {
        bool started = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30)) == "READY";
        for (int i = 0; started && i < 80; i++)
        {
            RaceDeliver(compactOutcomes[i % 4]);
            var earlier = raceOps[i * 7 % raceOps.Count];
            raceStatusesSafe &= PriorOrUnknown(raceJournal.Status(earlier.Capture.OperationId), earlier.Result);
            try { using var again = raceJournal.Begin(earlier.Capture, compactDestination, 1); raceReplaysExact &= again.Previous == earlier.Result; }
            catch (BeamKeepException ex) when (ex.Code == "JOURNAL_BUSY") { }
        }
        File.WriteAllText(stopFile, "");
        done = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(120));
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));
    }
    finally { if (!child.HasExited) child.Kill(); }
    var counts = done?.Split(' ') ?? [];
    bool compacted = child.ExitCode == 0 && counts.Length == 4 && counts[0] == "DONE" && int.Parse(counts[2]) > 0;
    Check(compacted && raceStatusesSafe && raceReplaysExact && raceAttempts == 92 && raceOps.Count + raceDeliveryBusy == raceAttempts && raceOps.Count > 12,
        "compaction in another process never reports a recorded operation as missing or changed");
    Check(raceOps.All(x => raceJournal.Status(x.Capture.OperationId) == x.Result) &&
        raceOps.All(x => { using var again = raceJournal.Begin(x.Capture, compactDestination, 1); return again.Previous == x.Result; }) &&
        !Directory.EnumerateFiles(Path.Combine(raceRoot, "operations-v1"), "*.jsonl").Any(),
        "compaction racing deliveries from another process loses and duplicates no operation");
}
// Hardened OperationReservations: >260 char data directory and pre-existing symlink/reparse refusal.
{
    var deepReserveData = Path.Combine(testRoot, "reserve-deep");
    while (deepReserveData.Length <= 265) deepReserveData = Path.Combine(deepReserveData, "nested-reservation-dir");
    Directory.CreateDirectory(@"\\?\" + deepReserveData);
    var deepReserveOp = Guid.NewGuid();
    Check(OperationReservations.TryReserve(deepReserveData, deepReserveOp), "operation reservation succeeds in a data directory beyond MAX_PATH");
    Check(!OperationReservations.TryReserve(deepReserveData, deepReserveOp), "duplicate operation reservation returns false in a deep data directory");

    var symReserveData = Path.Combine(testRoot, "reserve-reparse");
    var symReserveOps = Path.Combine(symReserveData, "append-operations");
    Directory.CreateDirectory(symReserveOps);
    var symOutside = Path.Combine(testRoot, "reserve-outside.txt");
    File.WriteAllText(symOutside, "untouched");
    var symTargetOp = Guid.NewGuid();
    var symFile = Path.Combine(symReserveOps, $"{symTargetOp:N}.reserved");
    bool symlinkCreated = false;
    try
    {
        File.CreateSymbolicLink(symFile, symOutside);
        symlinkCreated = true;
    }
    catch (Exception)
    {
        // Developer Mode / SeCreateSymbolicLinkPrivilege may not be enabled; test directory junction inside append-operations as fallback.
    }
    if (symlinkCreated)
    {
        Check(!OperationReservations.TryReserve(symReserveData, symTargetOp) && File.ReadAllText(symOutside) == "untouched",
            "operation reservation refuses a pre-existing symlink without touching its target");
    }
    var juncReserveData = Path.Combine(testRoot, "reserve-junction-data");
    Directory.CreateDirectory(juncReserveData);
    var juncTarget = Path.Combine(testRoot, "reserve-junction-target");
    Directory.CreateDirectory(juncTarget);
    if (!MakeJunction(Path.Combine(juncReserveData, "append-operations"), juncTarget)) throw new Exception("Reservation junction setup failed");
    bool juncRefused = false;
    try { OperationReservations.TryReserve(juncReserveData, Guid.NewGuid()); }
    catch (BeamKeepException ex) { juncRefused = ex.Code == "UNSUPPORTED_REPARSE_POINT"; }
    Check(juncRefused && !Directory.EnumerateFileSystemEntries(juncTarget).Any(), "operation reservation refuses an append-operations junction without writing outside");
}
// External journal lock holder still triggers JOURNAL_BUSY.
{
    var busyRoot = Path.Combine(testRoot, "journal-busy");
    var busyOpsDir = Path.Combine(busyRoot, "operations-v1");
    Directory.CreateDirectory(busyOpsDir);
    bool threwBusy = false;
    using (var externalLock = NamedLock.Acquire("Journal", busyOpsDir, ErrorCodes.JournalBusy))
    {
        Exception? workerError = null;
        var busyThread = new Thread(() =>
        {
            try { new OperationJournal(busyRoot, TimeSpan.FromMilliseconds(200)).Begin(capture with { OperationId = Guid.NewGuid() }, configuration.Routing.Destinations[0], 1).Dispose(); }
            catch (BeamKeepException ex) { threwBusy = ex.Code == ErrorCodes.JournalBusy; }
            catch (Exception ex) { workerError = ex; }
        });
        busyThread.Start();
        busyThread.Join();
        if (workerError is not null) throw workerError;
    }
    Check(threwBusy, "external journal mutex holder triggers JOURNAL_BUSY");
}
// Duplicate-predicate rejection parity between ConfigurationStore.Validate and RoutingEngine.Resolve.
foreach (var dupRules in new[]
{
    new[] { new RoutingRule("r1", "example.com", true, "research"), new RoutingRule("r2", "EXAMPLE.COM.", true, "research") },
    new[] { new RoutingRule("r1", "bücher.example", false, "research"), new RoutingRule("r2", "xn--bcher-kva.example", false, "research") },
})
{
    var dupConfig = WithLocations(validRouting with { Rules = dupRules });
    bool storeRejected = false;
    try { ConfigurationStore.Validate(dupConfig); } catch (BeamKeepException ex) { storeRejected = ex.Code == ErrorCodes.InvalidConfiguration; }
    var routed = RoutingEngine.Resolve(capture, dupConfig.Routing);
    Check(storeRejected && routed is { Status: RoutingStatus.Rejected, ErrorCode: "invalid_configuration", ReasonCode: "CONFIG_INVALID" },
        "duplicate canonical rule predicate is rejected by both ConfigurationStore and RoutingEngine");
}
// Invariant I6: the native side has no network client. A new reference must be reviewed.
var networkReferences = new[] { typeof(SafeVault).Assembly, typeof(CapturePolicy).Assembly }
    .SelectMany(a => a.GetReferencedAssemblies()).Select(r => r.Name!)
    .Where(n => n.StartsWith("System.Net", StringComparison.Ordinal) && n is not "System.Net.Primitives").ToArray();
Check(networkReferences.Length == 0, "native assemblies reference no network client (" + string.Join(",", networkReferences) + ")");
bool MakeJunction(string link, string target)
{
    using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", "mklink", "/J", link, target }, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
    process.StandardOutput.ReadToEnd(); process.WaitForExit();
    return process.ExitCode == 0;
}
// Deterministic swap in the window between pinning the folder chain and opening the note:
// the authorized folder moves away and a junction to an outside folder takes its name.
var pinVault = Path.Combine(testRoot, "pin-vault"); var pinFolder = Path.Combine(pinVault, "Notes"); var pinMoved = pinFolder + "-moved";
var pinOutside = Path.Combine(testRoot, "pin-outside");
Directory.CreateDirectory(pinFolder); Directory.CreateDirectory(pinOutside);
File.WriteAllText(Path.Combine(pinFolder, "log.md"), "# Log\n"); File.WriteAllText(Path.Combine(pinOutside, "log.md"), "# Outside\n");
var pinLocation = SafeVault.Authorize("pin", pinVault, "Notes");
var pinExisting = SafeVault.AuthorizeExisting("pin-log", pinVault, "Notes", "log.md");
Directory.CreateDirectory(Path.Combine(testRoot, "pin-state"));
LocalWriteResult SwapBeforeOpen(Func<LocalWriteResult> write)
{
    bool swapped = false;
    SafeVault.BeforeChildOpen = path =>
    {
        if (path != pinFolder) return;
        SafeVault.BeforeChildOpen = null;
        Directory.Move(pinFolder, pinMoved);
        swapped = MakeJunction(pinFolder, pinOutside);
    };
    try { return write(); }
    finally
    {
        SafeVault.BeforeChildOpen = null;
        if (Directory.Exists(pinMoved)) { if (Directory.Exists(pinFolder)) Directory.Delete(pinFolder); Directory.Move(pinMoved, pinFolder); }
        if (!swapped) throw new Exception("Pinned-folder swap setup failed");
    }
}
var pinCreate = Guid.NewGuid();
var pinSourceKey = SourceIdentity.FromUrl("https://example.com/pinned").Key;
var pinResults = new[]
{
    SwapBeforeOpen(() => SafeVault.Create(pinLocation, pinCreate, [9])),
    SwapBeforeOpen(() => SafeVault.Append(pinLocation, pinSourceKey, Guid.NewGuid(), Encoding.UTF8.GetBytes("> Pinned\n"))),
    SwapBeforeOpen(() => SafeVault.AppendExisting(pinExisting, Guid.NewGuid(), Encoding.UTF8.GetBytes("> Pinned\n"), Path.Combine(testRoot, "pin-state"))),
};
Check(Directory.GetFileSystemEntries(pinOutside).Length == 1 && File.ReadAllText(Path.Combine(pinOutside, "log.md")) == "# Outside\n",
    "folder swapped for a junction after pinning never redirects a write outside");
Check(pinResults.All(r => r.Status is "confirmed" or "rejected") &&
    (pinResults[0].Status != "confirmed" || File.Exists(Path.Combine(pinFolder, $"capture-{pinCreate:N}.md"))) &&
    (pinResults[1].Status != "confirmed" || File.Exists(Path.Combine(pinFolder, $"source-v1-{pinSourceKey}.md"))) &&
    (pinResults[2].Status != "confirmed" || File.ReadAllText(Path.Combine(pinFolder, "log.md")) == "# Log\n\n> Pinned\n"),
    "write after a pinned-folder swap lands only in the authorized folder");
Check(pinResults.All(r => r.Status == "confirmed"), "every write mode follows the pinned folder identity after a swap");
// Namespace replacement: the authorized folder is repeatedly moved away and replaced by a
// junction to an outside folder or by a new folder while create-new writes run.
var raceVault = Path.Combine(testRoot, "race-vault");
var raceFolder = Path.Combine(raceVault, "Swap");
var raceMoved = raceFolder + "-moved";
var raceOutside = Path.Combine(testRoot, "race-outside");
Directory.CreateDirectory(raceFolder); Directory.CreateDirectory(raceOutside);
var raceLocation = SafeVault.Authorize("race", raceVault, "Swap");
var raceResults = new System.Collections.Concurrent.ConcurrentBag<(Guid Id, LocalWriteResult Result)>();
using var raceStop = new CancellationTokenSource();
var raceWriter = Task.Run(() =>
{
    while (!raceStop.IsCancellationRequested) { var id = Guid.NewGuid(); raceResults.Add((id, SafeVault.Create(raceLocation, id, [7]))); }
});
bool Retry(Action action)
{
    for (int attempt = 0; attempt < 400; attempt++)
    {
        try { action(); return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Thread.Sleep(5); }
    }
    return false;
}
// Swap until each kind has happened enough times; only an exhausted time budget fails.
int junctionSwaps = 0, folderSwaps = 0, swapAttempts = 0; bool decoyLeak = false, restored = true;
var raceBudget = System.Diagnostics.Stopwatch.StartNew();
while (restored && (junctionSwaps < 3 || folderSwaps < 3) && raceBudget.Elapsed < TimeSpan.FromSeconds(30))
{
    swapAttempts++;
    try { Directory.Move(raceFolder, raceMoved); }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Thread.Sleep(1); continue; }
    if (junctionSwaps <= folderSwaps) { if (MakeJunction(raceFolder, raceOutside)) junctionSwaps++; }
    else { Directory.CreateDirectory(raceFolder); folderSwaps++; }
    Thread.Sleep(3);
    if (Directory.Exists(raceFolder))
    {
        bool isJunction = (File.GetAttributes(raceFolder) & FileAttributes.ReparsePoint) != 0;
        if (!isJunction && Directory.EnumerateFileSystemEntries(raceFolder).Any()) decoyLeak = true;
        restored = Retry(() => Directory.Delete(raceFolder));
    }
    restored = restored && Retry(() => Directory.Move(raceMoved, raceFolder));
}
raceStop.Cancel(); await raceWriter;
Check(restored && junctionSwaps >= 3 && folderSwaps >= 3 && raceResults.Any(x => x.Result.Status == "confirmed"), "namespace replacement campaign ran junction and folder swaps during writes");
var raceConfirmed = raceResults.Where(x => x.Result.Status == "confirmed").Select(x => $"capture-{x.Id:N}.md").ToHashSet();
var raceFiles = Directory.GetFiles(raceFolder).Select(Path.GetFileName).ToHashSet();
Check(!Directory.EnumerateFileSystemEntries(raceOutside).Any() && !decoyLeak, "namespace replacement never writes outside the authorized folder");
Check(raceFiles.SetEquals(raceConfirmed) && raceFiles.All(f => File.ReadAllBytes(Path.Combine(raceFolder, f!)).SequenceEqual(new byte[] { 7 })),
    "namespace replacement confirms exactly the notes present in the authorized folder");
Check(raceResults.All(x => x.Result.Status is "confirmed" or "rejected"), "namespace replacement yields only confirmed or known-rejected create outcomes");
Console.WriteLine($"INFO namespace campaign: {raceResults.Count} writes, {raceConfirmed.Count} confirmed, {swapAttempts} swap attempts, {junctionSwaps} junction and {folderSwaps} folder swaps");
ContractChecks.Run(Check, testRoot);
// Phase 2 backend tests: DestinationCheckStore, ConfigurationEditor.ReloadOrSetup, QuickCaptureService, DeleteTestNote, BrowserSetupChecker.
{
    var p2Root = Path.Combine(testRoot, "phase2-backend");
    var p2Vault = Path.Combine(p2Root, "vault");
    var p2State = Path.Combine(p2Root, "state");
    Directory.CreateDirectory(Path.Combine(p2Vault, "NewNotes"));
    Directory.CreateDirectory(Path.Combine(p2Vault, "ByPage"));
    Directory.CreateDirectory(Path.Combine(p2Vault, "Existing"));
    var p2ExistingPath = Path.Combine(p2Vault, "Existing", "Log.md");
    File.WriteAllText(p2ExistingPath, "# Log\n");

    // 1. ReloadOrSetup resets cleanly on missing settings without losing CanSave, and refuses corrupt JSON.
    var p2Store = new ConfigurationStore(p2State);
    var p2Editor = new ConfigurationEditor(p2Store);
    Check(!p2Editor.ReloadOrSetup() && p2Editor.CanSave && p2Editor.LoadError is null, "ReloadOrSetup resets cleanly on first run without configuration.json");
    var p2LocCreate = SafeVault.Authorize("p2-create", p2Vault, "NewNotes");
    var p2LocAppend = SafeVault.Authorize("p2-append", p2Vault, "ByPage");
    var p2LocExisting = SafeVault.AuthorizeExisting("p2-existing", p2Vault, "Existing", "Log.md");
    var p2Config = new WindowsConfiguration(
        new(1, 1,
            [new("p2-create", "New Notes", "markdown", "create"), new("p2-append", "By Page", "markdown", "append"), new("p2-existing", "Existing Log", "markdown", "append-existing")],
            [new("p2-rule", "quick.example", false, "p2-append")],
            "p2-create"),
        [p2LocCreate, p2LocAppend, p2LocExisting]);
    p2Editor.Commit(_ => p2Config);
    Check(p2Editor.ReloadOrSetup() && p2Editor.Current.Routing.Destinations.Count == 3, "ReloadOrSetup loads saved settings when present");

    // 2. DestinationCheckStore persists checks separately from configuration.json (leaving revision & undo intact).
    var checkStore = new DestinationCheckStore(p2State);
    var beforeCheckBytes = File.ReadAllBytes(p2Store.ConfigurationPath);
    var checkedAt = DateTimeOffset.Parse("2026-11-26T12:34:56Z");
    checkStore.Record("p2-create", "Folder found · No write test", false, checkedAt);
    Check(File.ReadAllBytes(p2Store.ConfigurationPath).SequenceEqual(beforeCheckBytes) && checkStore.Load()["p2-create"].CheckedAtUtc == checkedAt,
        "DestinationCheckStore persists check timestamps separately from configuration.json");
    checkStore.Remove("p2-create");
    Check(!checkStore.Load().ContainsKey("p2-create"), "DestinationCheckStore removes cleared destination check entries");

    // 3. QuickCaptureService without URL uses local desktop provenance and enforces replay protection.
    var qcOp1 = Guid.NewGuid();
    var qcCapturedAt = DateTimeOffset.Parse("2026-11-26T12:00:00Z");
    var qcInvalidText = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "\uD800", null, null, null, qcCapturedAt));
    var qcInvalidTitle = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Text", "\uDC00", "https://quick.example/post", null, qcCapturedAt));
    Check(qcInvalidText is { Status: "rejected", ErrorCode: "INVALID_TEXT" } &&
        qcInvalidTitle is { Status: "rejected", ErrorCode: "INVALID_TITLE" } &&
        !Directory.Exists(Path.Combine(p2State, "operations-v1")) &&
        Directory.GetFiles(p2Vault, "*.md", SearchOption.AllDirectories).SequenceEqual([p2ExistingPath]) &&
        File.ReadAllText(p2ExistingPath) == "# Log\n",
        "QuickCaptureService rejects malformed Unicode before reserving or writing");
    var qcRes1 = QuickCaptureService.Deliver(p2Store, new(qcOp1, "Quick desktop note", "Desktop Title", null, null, qcCapturedAt));
    var qcNote1 = Path.Combine(p2Vault, "NewNotes", $"capture-{qcOp1:N}.md");
    var qcNoteBytes = File.Exists(qcNote1) ? File.ReadAllBytes(qcNote1) : [];
    Check(qcRes1.Status == "confirmed" && qcRes1.DestinationLabel == "New Notes" && File.Exists(qcNote1) &&
        File.ReadAllText(qcNote1).Contains("Source: Desktop Title (Desktop quick capture)") &&
        !File.ReadAllText(qcNote1).Contains("http://") && !File.ReadAllText(qcNote1).Contains("https://"),
        "QuickCaptureService delivers URL-omitted capture with clean local desktop provenance");
    var qcReplaySame = QuickCaptureService.Deliver(p2Store, new(qcOp1, "Quick desktop note", "Desktop Title", null, null, qcCapturedAt));
    Check(qcReplaySame is { Status: "confirmed", DestinationLabel: null } && File.ReadAllBytes(qcNote1).SequenceEqual(qcNoteBytes),
        "QuickCaptureService returns original receipt on exact desktop replay without rewriting");
    var qcReplayMismatch = QuickCaptureService.Deliver(p2Store, new(qcOp1, "Changed text", "Desktop Title", null, null, qcCapturedAt));
    Check(qcReplayMismatch is { Status: "rejected", ErrorCode: "OPERATION_ID_REUSED" }, "QuickCaptureService enforces journal replay protection on desktop captures");
    var qcByPageNoUrl = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Needs URL", "", "", "p2-append", DateTimeOffset.Parse("2026-11-26T12:00:00Z")));
    Check(qcByPageNoUrl is { Status: "rejected", ErrorCode: "UNSUPPORTED_APPEND_SOURCE" }, "QuickCaptureService refuses By page without a source URL");
    var qcExistingNoUrl = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Existing desktop entry", "", null, "p2-existing", DateTimeOffset.Parse("2026-11-26T12:00:00Z")));
    Check(qcExistingNoUrl.Status == "confirmed" && File.ReadAllText(p2ExistingPath).Contains("> Existing desktop entry"),
        "QuickCaptureService appends URL-omitted capture to One note destination");

    // 4. QuickCaptureService with URL validates strictly and routes via website rules.
    var qcInvalidUrl = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Bad url", "", "file:///etc/passwd", null, DateTimeOffset.Parse("2026-11-26T12:00:00Z")));
    Check(qcInvalidUrl is { Status: "rejected", ErrorCode: "INVALID_PAGE_URL" }, "QuickCaptureService keeps web URL validation strict");
    var qcRoutedUrl = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Routed quick capture", "Web Note", "https://quick.example/post", null, DateTimeOffset.Parse("2026-11-26T12:00:00Z")));
    Check(qcRoutedUrl.Status == "confirmed" && qcRoutedUrl.DestinationLabel == "By Page", "QuickCaptureService routes URL captures through website rules");
    var qcRoutedBlank = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Route a blank place", null, "https://quick.example/post", "", qcCapturedAt));
    var qcDefaultBlank = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Use the default place", null, "https://unmatched.example/post", " ", qcCapturedAt));
    var qcExplicitUnknown = QuickCaptureService.Deliver(p2Store, new(Guid.NewGuid(), "Unknown place", null, "https://quick.example/post", "p2-missing", qcCapturedAt));
    Check(qcRoutedBlank is { Status: "confirmed", DestinationLabel: "By Page" } &&
        qcDefaultBlank is { Status: "confirmed", DestinationLabel: "New Notes" } &&
        qcExplicitUnknown is { Status: "rejected", ErrorCode: "UNKNOWN_DESTINATION" },
        "QuickCaptureService uses automatic URL routing for a blank place and rejects an unknown explicit place");

    // 5. Removable test capture + SafeVault.DeleteTestNote safety guards.
    var (testRes, testFile) = QuickCaptureService.DeliverTestCapture(p2Store, p2Config.Routing.Destinations[0], p2LocCreate, p2Config.Routing.Revision);
    var testFullPath = testFile is null ? "" : Path.Combine(p2Vault, "NewNotes", testFile);
    Check(testRes.Status == "confirmed" && testFile is not null && File.Exists(testFullPath), "DeliverTestCapture writes a synthetic removable test note");
    Check(SafeVault.DeleteTestNote(p2LocCreate, testFile!) && !File.Exists(testFullPath), "DeleteTestNote removes the synthetic test note via pinned handle");
    var nonTestCapture = Path.Combine(p2Vault, "NewNotes", $"capture-{qcOp1:N}.md");
    bool refusedRealNoteDelete = false;
    try { SafeVault.DeleteTestNote(p2LocCreate, $"capture-{qcOp1:N}.md"); }
    catch (BeamKeepException ex) { refusedRealNoteDelete = ex.Code == ErrorCodes.UnsafeDestination; }
    Check(refusedRealNoteDelete && File.Exists(nonTestCapture), "DeleteTestNote refuses to delete non-test user notes");

    // 6. BrowserSetupChecker manifest and host handshake verification (without modifying HKCU).
    var noReg = await BrowserSetupChecker.CheckManifestsAsync(null, null);
    Check(!noReg.Chrome.Ready && noReg.Chrome.StatusText == "Not registered" && !noReg.Edge.Ready, "BrowserSetupChecker reports Not registered when manifest path is absent");
    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found from " + AppContext.BaseDirectory);
    }
    var repoRootDir = FindRepoRoot();
    var hostExeCandidate = new[]
    {
        Path.Combine(repoRootDir, "src", "BeamKeep.Host", "bin", "Debug", "net10.0-windows", "BeamKeep.Host.exe"),
        Path.Combine(repoRootDir, "src", "BeamKeep.Host", "bin", "Debug", "net10.0-windows", "win-x64", "BeamKeep.Host.exe")
    }.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("Built BeamKeep.Host.exe not found.");
    {
        var checkerDir = Path.Combine(p2Root, "browser-check");
        Directory.CreateDirectory(checkerDir);
        var hostStageDir = Path.Combine(checkerDir, "host");
        Directory.CreateDirectory(hostStageDir);
        foreach (var f in Directory.GetFiles(Path.GetDirectoryName(hostExeCandidate)!))
            File.Copy(f, Path.Combine(hostStageDir, Path.GetFileName(f)), overwrite: true);
        var testOrigin = "chrome-extension://iciolpmonfkjkfafodibpelfhcjfphdg/";
        File.WriteAllText(Path.Combine(hostStageDir, "allowed-origins.json"), JsonSerializer.Serialize(new[] { testOrigin }));
        var validManifest = Path.Combine(checkerDir, "com.beamkeep.host.json");
        File.WriteAllText(validManifest, JsonSerializer.Serialize(new
        {
            name = "com.beamkeep.host",
            description = "BeamKeep",
            path = Path.Combine(hostStageDir, "BeamKeep.Host.exe"),
            type = "stdio",
            allowed_origins = new[] { testOrigin }
        }));
        var readyReport = await BrowserSetupChecker.CheckManifestsAsync(validManifest, Path.Combine(checkerDir, "missing.json"));
        Check(readyReport.Chrome.Ready && readyReport.Chrome.StatusText == "Ready (handshake verified)" && !readyReport.Edge.Ready,
            "BrowserSetupChecker verifies real host handshake from valid native manifest without touching HKCU");
    }

    // 7. SettingsMessages.CaptureOutcomeMessage keeps unknown/partial uncertain and gives specific rejection guidance.
    {
        var unknownMsg = SettingsMessages.CaptureOutcomeMessage(ProtocolStatus.Unknown, ErrorCodes.DestinationUnavailable);
        var partialMsg = SettingsMessages.CaptureOutcomeMessage(ProtocolStatus.Partial, ErrorCodes.WriteVerificationFailed);
        var diskFullMsg = SettingsMessages.CaptureOutcomeMessage(ProtocolStatus.Rejected, ErrorCodes.DiskFull);
        var journalBusyMsg = SettingsMessages.CaptureOutcomeMessage(ProtocolStatus.Rejected, ErrorCodes.JournalBusy);
        var permMsg = SettingsMessages.CaptureOutcomeMessage(ProtocolStatus.Rejected, ErrorCodes.PermissionDenied);
        Check(unknownMsg.Contains("unknown", StringComparison.OrdinalIgnoreCase) &&
              !unknownMsg.Contains("Nothing was saved", StringComparison.OrdinalIgnoreCase) &&
              !unknownMsg.Contains("unavailable", StringComparison.OrdinalIgnoreCase) &&
              partialMsg.Contains("partially", StringComparison.OrdinalIgnoreCase) &&
              !partialMsg.Contains("Nothing was saved", StringComparison.OrdinalIgnoreCase) &&
              diskFullMsg.Contains("drive is full", StringComparison.OrdinalIgnoreCase) &&
              journalBusyMsg.Contains("still being recorded", StringComparison.OrdinalIgnoreCase) &&
              permMsg.Contains("denied access", StringComparison.OrdinalIgnoreCase),
            "desktop capture outcome messages preserve uncertainty on unknown/partial and guide pre-write rejections");
    }

    // 8. ConfigurationStore.Load wraps JsonException, SaveBytes supports >260 paths + read-back, and RestorePrevious / Quarantine preserve corrupt files.
    {
        var deepConfigDir = Path.Combine(p2Root, new string('c', 120), new string('d', 120), "state");
        var deepStore = new ConfigurationStore(deepConfigDir);
        var cfg1 = new WindowsConfiguration(new(1, 1, [new("p1", "Place One", "markdown", WriteModes.Create)], [], "p1"),
            [new DestinationLocation("p1", Path.GetPathRoot(p2Root)!, "Vault", "r1", "f1")]);
        var cfg2 = cfg1 with
        {
            Routing = cfg1.Routing with
            {
                Revision = 2,
                Destinations = [new("p1", "Place One", "markdown", WriteModes.Create), new("p2", "Place Two", "markdown", WriteModes.Create)]
            },
            Locations =
            [
                new DestinationLocation("p1", Path.GetPathRoot(p2Root)!, "Vault", "r1", "f1"),
                new DestinationLocation("p2", Path.GetPathRoot(p2Root)!, "Vault2", "r1", "f2")
            ]
        };
        deepStore.Save(cfg1);
        deepStore.Save(cfg2, expectedRevision: 1);
        Check(deepConfigDir.Length > 260 && deepStore.Load().Routing.Revision == 2 && deepStore.InspectPrevious() is { Exists: true, Valid: true, Revision: 1, DestinationCount: 1 },
            "ConfigurationStore SaveBytes and InspectPrevious work cleanly in a >260-char data directory");

        File.WriteAllText(@"\\?\" + deepStore.ConfigurationPath, "{corrupt json");
        bool wrappedInvalidConfig = false;
        try { deepStore.Load(); }
        catch (BeamKeepException ex) { wrappedInvalidConfig = ex.Code == ErrorCodes.InvalidConfiguration; }
        Check(wrappedInvalidConfig, "ConfigurationStore.Load wraps malformed JSON as BeamKeepException(INVALID_CONFIGURATION)");

        var editorForRecovery = new ConfigurationEditor(deepStore);
        string? archivedCorrupt = editorForRecovery.RestorePrevious();
        Check(editorForRecovery.LoadError is null &&
              editorForRecovery.Current.Routing.Destinations.Count == 1 &&
              editorForRecovery.Current.Routing.Revision == 2 &&
              archivedCorrupt is not null &&
              File.Exists(@"\\?\" + Path.Combine(deepConfigDir, archivedCorrupt)),
            "ConfigurationEditor.RestorePrevious restores validated .previous snapshot and archives corrupt file");

        File.WriteAllText(@"\\?\" + deepStore.ConfigurationPath, "{corrupt again");
        var editorForQuarantine = new ConfigurationEditor(deepStore);
        string? quarantined = editorForQuarantine.QuarantineUnreadableAndReset();
        Check(editorForQuarantine.LoadError is null &&
              editorForQuarantine.CanSave &&
              editorForQuarantine.Current.Routing.Destinations.Count == 0 &&
              quarantined is not null &&
              File.Exists(@"\\?\" + Path.Combine(deepConfigDir, quarantined)),
            "ConfigurationEditor.QuarantineUnreadableAndReset archives corrupt file and resets cleanly");
    }

    // 9. DiagnosticLog records privacy-safe allowlist telemetry only and captures DestinationCheckStore load errors.
    {
        var diagDir = Path.Combine(p2Root, "diag-check");
        var canaryText = "SENSITIVE_PASSAGE_BODY";
        var canaryUrl = "https://secret.example/path?token=xyz";
        var canaryPath = @"C:\SecretVault\PrivateNote.md";
        DiagnosticLog.Record(diagDir, "host", "host.unhandled-error", durationMs: 42, correlationId: Guid.NewGuid().ToString("N"), detailCode: ErrorCodes.DeliveryInterrupted);
        DiagnosticLog.Record(diagDir, canaryPath, canaryUrl, durationMs: 1, correlationId: "id", detailCode: canaryText);
        var checkStoreForDiag = new DestinationCheckStore(diagDir);
        Directory.CreateDirectory(diagDir);
        File.WriteAllText(checkStoreForDiag.FilePath, "{bad checks");
        var loadedChecks = checkStoreForDiag.Load();
        var recent = DiagnosticLog.ReadRecent(diagDir, 10);
        string summary = DiagnosticLog.BuildSanitizedSummary(diagDir, null, ErrorCodes.InvalidConfiguration, null, 3);
        string rawDiagFile = File.ReadAllText(DiagnosticLog.FilePath(diagDir));
        Check(loadedChecks.Count == 0 &&
              recent.Any(r => r.EventCode == "host.unhandled-error" && r.DetailCode == ErrorCodes.DeliveryInterrupted) &&
              recent.Any(r => r.EventCode == "checks.load-failed") &&
              !rawDiagFile.Contains("SENSITIVE_PASSAGE_BODY", StringComparison.Ordinal) &&
              !rawDiagFile.Contains("https://", StringComparison.Ordinal) &&
              !rawDiagFile.Contains("?token=xyz", StringComparison.Ordinal) &&
              !rawDiagFile.Contains(@"C:\SecretVault", StringComparison.Ordinal) &&
              summary.Contains("JournalRecords: 3 / 50000", StringComparison.Ordinal),
            "DiagnosticLog omits capture, URL, and path canaries while recording allowlist diagnostics");

        DiagnosticLog.Record(diagDir, "app", "settings.save-failed", detailCode: ErrorCodes.ConfigurationBusy);
        DiagnosticLog.Record(diagDir, "app", "settings.save-failed", detailCode: canaryPath);
        DiagnosticLog.Record(diagDir, "app", "settings.undo-failed", detailCode: ErrorCodes.NoUndo);
        DiagnosticLog.Record(diagDir, "app", "settings.undo-failed", detailCode: canaryUrl);
        checkStoreForDiag.Record("dest-ro", $"{canaryText} {canaryUrl} {canaryPath}", true);
        File.SetAttributes(checkStoreForDiag.FilePath, FileAttributes.ReadOnly);
        try { checkStoreForDiag.Remove("dest-ro"); }
        finally { File.SetAttributes(checkStoreForDiag.FilePath, FileAttributes.Normal); }
        var recentAfter = DiagnosticLog.ReadRecent(diagDir, 20);
        string summaryAfter = DiagnosticLog.BuildSanitizedSummary(diagDir, null, ErrorCodes.InvalidConfiguration, null, 3);
        string rawDiagAfter = File.ReadAllText(DiagnosticLog.FilePath(diagDir));
        Check(recentAfter.Any(r => r.EventCode == "settings.save-failed" && r.DetailCode == ErrorCodes.ConfigurationBusy) &&
              recentAfter.Any(r => r.EventCode == "settings.save-failed" && r.DetailCode is null) &&
              recentAfter.Any(r => r.EventCode == "settings.undo-failed" && r.DetailCode == ErrorCodes.NoUndo) &&
              recentAfter.Any(r => r.EventCode == "settings.undo-failed" && r.DetailCode is null) &&
              recentAfter.Any(r => r.EventCode == "checks.remove-failed" && r.DetailCode is null) &&
              summaryAfter.Contains("settings.save-failed (CONFIGURATION_BUSY)", StringComparison.Ordinal) &&
              summaryAfter.Contains("settings.undo-failed (NO_UNDO)", StringComparison.Ordinal) &&
              summaryAfter.Contains("checks.remove-failed", StringComparison.Ordinal) &&
              !rawDiagAfter.Contains("SENSITIVE_PASSAGE_BODY", StringComparison.Ordinal) &&
              !rawDiagAfter.Contains("https://", StringComparison.Ordinal) &&
              !rawDiagAfter.Contains("?token=xyz", StringComparison.Ordinal) &&
              !rawDiagAfter.Contains(@"C:\SecretVault", StringComparison.Ordinal) &&
              !summaryAfter.Contains("SENSITIVE_PASSAGE_BODY", StringComparison.Ordinal) &&
              !summaryAfter.Contains("https://", StringComparison.Ordinal) &&
              !summaryAfter.Contains("?token=xyz", StringComparison.Ordinal) &&
              !summaryAfter.Contains(@"C:\SecretVault", StringComparison.Ordinal),
            "DiagnosticLog records settings save/undo and check-removal allowlist events without leaking paths or text");
    }

    // 10. P-A4a telemetry events, DurationMs clamping, CorrelationId sanitization/formatting, journal ceiling warnings, and DeliverTestCapture operationId correlation.
    {
        var diagP4a = Path.Combine(p2Root, "diag-p4a");
        var canaryText = "SENSITIVE_PASSAGE_BODY";
        var canaryUrl = "https://secret.example/path?token=xyz";
        var canaryPath = @"C:\SecretVault\PrivateNote.md";
        var corrGuid1 = Guid.NewGuid();
        var corrGuid2 = Guid.NewGuid();
        string corrN1 = corrGuid1.ToString("N");
        string corrD2 = corrGuid2.ToString("D");
        string corrN2 = corrGuid2.ToString("N");

        DiagnosticLog.Record(diagP4a, "app", "clipboard.busy", durationMs: 17);
        DiagnosticLog.Record(diagP4a, "app", "destination.auth-failed", durationMs: -5, detailCode: ErrorCodes.DestinationUnavailable);
        DiagnosticLog.Record(diagP4a, "app", "destination.test-delete-failed", durationMs: 25, detailCode: ErrorCodes.UnsafeDestination);
        DiagnosticLog.Record(diagP4a, "app", "capture.quick-failed", durationMs: 123, correlationId: corrN1, detailCode: ErrorCodes.DestinationBusy);
        DiagnosticLog.Record(diagP4a, "app", "capture.test-failed", durationMs: 88, correlationId: corrD2, detailCode: ErrorCodes.JournalFull);
        DiagnosticLog.Record(diagP4a, "app", canaryUrl, durationMs: 4, correlationId: canaryText, detailCode: canaryPath);

        var p4aRecent = DiagnosticLog.ReadRecent(diagP4a, 20);
        string p4aSummary = DiagnosticLog.BuildSanitizedSummary(diagP4a, null, null, null, 39_999);
        string p4aSummary80 = DiagnosticLog.BuildSanitizedSummary(diagP4a, null, null, null, 40_000);
        string p4aSummary100 = DiagnosticLog.BuildSanitizedSummary(diagP4a, null, null, null, 50_000);
        string rawP4a = File.ReadAllText(DiagnosticLog.FilePath(diagP4a));

        Check(p4aRecent.Any(r => r.EventCode == "clipboard.busy" && r.DurationMs == 17) &&
              p4aRecent.Any(r => r.EventCode == "destination.auth-failed" && r.DurationMs == 0 && r.DetailCode == ErrorCodes.DestinationUnavailable) &&
              p4aRecent.Any(r => r.EventCode == "destination.test-delete-failed" && r.DurationMs == 25 && r.DetailCode == ErrorCodes.UnsafeDestination) &&
              p4aRecent.Any(r => r.EventCode == "capture.quick-failed" && r.DurationMs == 123 && r.CorrelationId == corrN1 && r.DetailCode == ErrorCodes.DestinationBusy) &&
              p4aRecent.Any(r => r.EventCode == "capture.test-failed" && r.DurationMs == 88 && r.CorrelationId == corrN2 && r.DetailCode == ErrorCodes.JournalFull) &&
              p4aRecent.Any(r => r.EventCode == "unknown.event" && r.CorrelationId is null && r.DetailCode is null),
            "DiagnosticLog records P-A4a allowlist events, clamps negative DurationMs, and normalizes/sanitizes CorrelationId");

        Check(p4aSummary.Contains($"capture.quick-failed (DESTINATION_BUSY) 123ms id={corrN1}", StringComparison.Ordinal) &&
              p4aSummary.Contains($"capture.test-failed (JOURNAL_FULL) 88ms id={corrN2}", StringComparison.Ordinal) &&
              !p4aSummary.Contains("4ms id=", StringComparison.Ordinal) &&
              !rawP4a.Contains("SENSITIVE_PASSAGE_BODY", StringComparison.Ordinal) &&
              !rawP4a.Contains("https://", StringComparison.Ordinal) &&
              !rawP4a.Contains("?token=xyz", StringComparison.Ordinal) &&
              !rawP4a.Contains(@"C:\SecretVault", StringComparison.Ordinal) &&
              !p4aSummary.Contains("SENSITIVE_PASSAGE_BODY", StringComparison.Ordinal) &&
              !p4aSummary.Contains("https://", StringComparison.Ordinal) &&
              !p4aSummary.Contains("?token=xyz", StringComparison.Ordinal) &&
              !p4aSummary.Contains(@"C:\SecretVault", StringComparison.Ordinal),
            "DiagnosticLog formats sanitized correlation IDs in RecentEvents and strips canaries");

        Check(p4aSummary.Contains("JournalRecords: 39999 / 50000", StringComparison.Ordinal) &&
              !p4aSummary.Contains("JournalWarning:", StringComparison.Ordinal) &&
              p4aSummary80.Contains("JournalRecords: 40000 / 50000", StringComparison.Ordinal) &&
              p4aSummary80.Contains("JournalWarning:", StringComparison.Ordinal) &&
              p4aSummary80.Contains("80%", StringComparison.Ordinal) &&
              p4aSummary100.Contains("JournalRecords: 50000 / 50000", StringComparison.Ordinal) &&
              p4aSummary100.Contains("JournalWarning:", StringComparison.Ordinal) &&
              p4aSummary100.Contains("100%", StringComparison.Ordinal),
            "DiagnosticLog.BuildSanitizedSummary emits journal ceiling warnings at 80% (40000) and 100% (50000) only");

        var explicitOpId = Guid.NewGuid();
        var (corrTestRes, corrTestFile) = QuickCaptureService.DeliverTestCapture(p2Store, p2Config.Routing.Destinations[0], p2LocCreate, p2Config.Routing.Revision, explicitOpId);
        var corrTestPath = corrTestFile is null ? "" : Path.Combine(p2Vault, "NewNotes", corrTestFile);
        Check(corrTestRes.Status == "confirmed" &&
              corrTestFile == $"capture-{explicitOpId:N}.md" &&
              File.Exists(corrTestPath) &&
              SafeVault.DeleteTestNote(p2LocCreate, corrTestFile!),
            "DeliverTestCapture uses caller-supplied operationId when provided and preserves DeleteTestNote cleanup");

        // Regression: Guid.Empty correlationId rejection and DiagnosticLog.ReadRecent sanitization of tampered JSONL.
        var diagTamper = Path.Combine(p2Root, "diag-tamper");
        DiagnosticLog.Record(diagTamper, "app", "capture.quick-failed", durationMs: 12, correlationId: Guid.Empty.ToString("D"), detailCode: ErrorCodes.DestinationBusy);
        DiagnosticLog.Record(diagTamper, "app", "capture.test-failed", durationMs: 15, correlationId: Guid.Empty.ToString("N"), detailCode: ErrorCodes.JournalFull);
        string rawEmptyCorr = File.ReadAllText(DiagnosticLog.FilePath(diagTamper));
        var emptyCorrEntries = DiagnosticLog.ReadRecent(diagTamper, 10);
        string emptyCorrSummary = DiagnosticLog.BuildSanitizedSummary(diagTamper, null, null, null, 0);
        Check(emptyCorrEntries.Count == 2 &&
              emptyCorrEntries.All(e => e.CorrelationId is null) &&
              !rawEmptyCorr.Contains("00000000000000000000000000000000", StringComparison.Ordinal) &&
              rawEmptyCorr.Contains("\"correlationId\":null", StringComparison.Ordinal) &&
              !emptyCorrSummary.Contains("id=00000000000000000000000000000000", StringComparison.Ordinal),
            "DiagnosticLog rejects Guid.Empty correlationId in Record, ReadRecent, and BuildSanitizedSummary");

        File.AppendAllLines(DiagnosticLog.FilePath(diagTamper),
        [
            "{\"timestampUtc\":\"2026-12-01T00:00:00Z\",\"component\":\"https://evil.test?tok=1\",\"eventCode\":\"C:\\\\SecretVault\\\\evil\\r\\n\",\"durationMs\":-999,\"correlationId\":\"../../secret\",\"detailCode\":\"SENSITIVE_PASSAGE_BODY\",\"appVersion\":\"9.9.9\\r\\nINJECT\"}",
            "{\"timestampUtc\":\"2026-12-01T00:00:01Z\",\"component\":\"app\",\"eventCode\":\"capture.test-failed\",\"durationMs\":-1,\"correlationId\":\"00000000-0000-0000-0000-000000000000\",\"detailCode\":\"DESTINATION_UNAVAILABLE\",\"appVersion\":\"https://evil.test\"}"
        ]);
        var tamperedRead = DiagnosticLog.ReadRecent(diagTamper, 10);
        var tamperedFirst = tamperedRead[tamperedRead.Count - 2];
        var tamperedSecond = tamperedRead[tamperedRead.Count - 1];
        string tamperedSummary = DiagnosticLog.BuildSanitizedSummary(diagTamper, null, null, null, 0);
        Check(tamperedFirst.Component == "unknown" &&
              tamperedFirst.EventCode == "unknown.event" &&
              tamperedFirst.DurationMs == 0 &&
              tamperedFirst.CorrelationId is null &&
              tamperedFirst.DetailCode is null &&
              tamperedFirst.AppVersion == "unknown" &&
              tamperedSecond.Component == "app" &&
              tamperedSecond.EventCode == "capture.test-failed" &&
              tamperedSecond.DurationMs == 0 &&
              tamperedSecond.CorrelationId is null &&
              tamperedSecond.DetailCode == ErrorCodes.DestinationUnavailable &&
              tamperedSecond.AppVersion == "unknown" &&
              !tamperedSummary.Contains("id=00000000000000000000000000000000", StringComparison.Ordinal) &&
              !tamperedSummary.Contains("https://", StringComparison.Ordinal) &&
              !tamperedSummary.Contains("SecretVault", StringComparison.Ordinal) &&
              !tamperedSummary.Contains("SENSITIVE_PASSAGE_BODY", StringComparison.Ordinal) &&
              !tamperedSummary.Contains("INJECT", StringComparison.Ordinal),
            "DiagnosticLog.ReadRecent sanitizes tampered JSONL fields and rejects Guid.Empty");
    }
}
Console.WriteLine($"{count} Windows integration checks passed. Artifacts retained in the test output directory.");


internal static class TestNative
{
    // Fixture paths can exceed MAX_PATH in deep checkouts; this process is not longPathAware.
    internal static bool CreateHardLink(string path, string existing, IntPtr security) =>
        CreateHardLinkW(@"\\?\" + Path.GetFullPath(path), @"\\?\" + Path.GetFullPath(existing), security);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string path, string existing, IntPtr security);
}

internal sealed class LostResponseStream : MemoryStream
{
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
        ValueTask.FromException(new IOException("Simulated response transport loss."));
}

