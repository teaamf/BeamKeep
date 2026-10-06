using System.Text.Json;
using System.Text.Json.Nodes;
using BeamKeep.Core;
using BeamKeep.Windows;

// Cross-language native protocol contract. extension/test/contract.test.mjs reads
// the same corpus, so the host and the extension validator cannot drift apart.
internal static class ContractChecks
{
    public static void Run(Action<bool, string> check, string testRoot)
    {
        string directory = FindContractDirectory();
        var limits = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "limits.json")))!;
        int Limit(string name) => limits[name]!.GetValue<int>();

        check(Limits.MaxCaptureTextChars == Limit("maxCaptureTextChars") && CapturePolicy.MaxTextLength == Limit("maxCaptureTextChars") &&
            Limits.MaxSelectionUtf8Bytes == Limit("maxSelectionUtf8Bytes") && Limits.MaxTitleChars == Limit("maxTitleChars") &&
            Limits.MaxUrlChars == Limit("maxUrlChars") && Limits.MaxDestinations == Limit("maxDestinations") &&
            Limits.MaxDestinationIdChars == Limit("maxDestinationIdChars") && Limits.MaxDestinationLabelChars == Limit("maxDestinationLabelChars") &&
            Limits.MaxErrorCodeChars == Limit("maxErrorCodeChars") && NativeSession.MaximumRequestBytes == Limit("maxRequestBytes") &&
            NativeSession.MaximumResponseBytes == Limit("maxResponseBytes"), "host limits match the shared protocol contract");
        string[] statuses = [ProtocolStatus.Ready, ProtocolStatus.Confirmed, ProtocolStatus.NeedsDestination, ProtocolStatus.Rejected, ProtocolStatus.Partial, ProtocolStatus.Unknown];
        check(statuses.SequenceEqual(limits["statuses"]!.AsArray().Select(s => s!.GetValue<string>())), "host statuses match the shared protocol contract");

        var capture = new CapturePayload(Guid.NewGuid(), "a", "https://example.com/", null, "Title", DateTimeOffset.UtcNow);
        string longUrl = "https://example.com/" + new string('a', Limit("maxUrlChars") - "https://example.com/".Length);
        check(CapturePolicy.Validate(capture with { Text = new string('a', Limit("maxCaptureTextChars")) }) is null &&
            CapturePolicy.Validate(capture with { Text = new string('a', Limit("maxCaptureTextChars") + 1) }) == "invalid_text" &&
            CapturePolicy.Validate(capture with { Title = new string('a', Limit("maxTitleChars")) }) is null &&
            CapturePolicy.Validate(capture with { Title = new string('a', Limit("maxTitleChars") + 1) }) == "invalid_title" &&
            CapturePolicy.Validate(capture with { PageUrl = longUrl, FrameUrl = longUrl }) is null &&
            CapturePolicy.Validate(capture with { PageUrl = longUrl + "a" }) == "invalid_page_url" &&
            CapturePolicy.Validate(capture with { FrameUrl = longUrl + "a" }) == "invalid_frame_url",
            "host capture limits hold at each contract boundary");

        var produced = ProduceGoldenScenarios(Path.Combine(testRoot, "contract"));
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "responses.json")))!["valid"]!.AsArray();
        var names = golden.Select(c => c!["name"]!.GetValue<string>()).ToArray();
        check(names.Order(StringComparer.Ordinal).SequenceEqual(produced.Keys.Order(StringComparer.Ordinal)), "every golden protocol response has a host scenario");
        foreach (var item in golden)
        {
            string name = item!["name"]!.GetValue<string>();
            check(produced.TryGetValue(name, out var actual) && JsonNode.DeepEquals(item["response"], actual), "host response matches golden contract: " + name);
        }
    }

    // Each scenario uses the real session, store, journal and NTFS writer.
    static Dictionary<string, JsonNode> ProduceGoldenScenarios(string root)
    {
        string vault = Path.Combine(root, "vault");
        Directory.CreateDirectory(Path.Combine(vault, "Research"));
        Directory.CreateDirectory(Path.Combine(root, "state"));
        var store = new ConfigurationStore(Path.Combine(root, "state"));
        store.Save(new WindowsConfiguration(
            new(1, 1, [new("research", "Research")], [new("rule", "example.com", false, "research")], null),
            [SafeVault.Authorize("research", vault, "Research")]));
        var session = new NativeSession(store);
        var results = new Dictionary<string, JsonNode>();
        void Record(string name, NativeRequest request, Guid? operationId = null)
        {
            var node = JsonSerializer.SerializeToNode(session.Handle(request), ConfigurationStore.JsonOptions)!;
            if (node["requestId"]?.GetValue<string>() == request.RequestId.ToString()) node["requestId"] = "{requestId}";
            if (operationId is { } id && node["operationId"]?.GetValue<string>() == id.ToString()) node["operationId"] = "{operationId}";
            results[name] = node;
        }
        CapturePayload Capture(string url) => new(Guid.NewGuid(), "Contract passage", url, null, "Contract", DateTimeOffset.Parse("2026-10-06T12:00:00Z"));

        Record("handshake-ready", new(1, Guid.NewGuid(), "handshake"));
        Record("destinations-ready", new(1, Guid.NewGuid(), "destinations"));
        var unmatched = Capture("https://elsewhere.test/");
        Record("capture-needs-destination", new(1, Guid.NewGuid(), "capture", unmatched), unmatched.OperationId);
        var routed = Capture("https://example.com/article");
        Record("capture-confirmed", new(1, Guid.NewGuid(), "capture", routed), routed.OperationId);
        var misdirected = Capture("https://example.com/other");
        Record("capture-rejected-unknown-destination", new(1, Guid.NewGuid(), "capture", misdirected, DestinationId: "missing"), misdirected.OperationId);
        Record("status-confirmed", new(1, Guid.NewGuid(), "status", OperationId: routed.OperationId), routed.OperationId);
        var absent = Guid.NewGuid();
        Record("status-not-found", new(1, Guid.NewGuid(), "status", OperationId: absent), absent);
        return results;
    }

    static string FindContractDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, "contracts", "native-protocol-v1");
            if (File.Exists(Path.Combine(candidate, "limits.json"))) return candidate;
        }
        throw new InvalidOperationException("Protocol contract corpus not found.");
    }
}
