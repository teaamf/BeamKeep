using BeamKeep.Core;

var count = 0;
void Check(bool ok, string name) { if (!ok) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
var capture = new CapturePayload(Guid.NewGuid(), "First\r\n<script>x</script> ![[secret]]\n\n# Heading", "https://EXAMPLE.com/article", null, "A [title]", DateTimeOffset.Parse("2026-09-07T12:00:00Z"));
var destinations = new[] { new DestinationProfile("a", "Research"), new DestinationProfile("b", "Other") };
var config = new AppConfiguration(1, 1, destinations, [new("r1", "example.com", true, "a")], null);
Check(CapturePolicy.Validate(capture) is null, "valid capture");
Check(!UrlNormalizer.TryNormalize("javascript:alert(1)", out _), "reject script URL");
Check(!UrlNormalizer.TryNormalize("file:///private", out _), "reject file URL");
Check(!UrlNormalizer.TryNormalize("https://user:secret@example.com/", out _), "reject credentials");
Check(!UrlNormalizer.TryNormalize("https://example.com/\nattack", out _), "reject controls");
Check(UrlNormalizer.TryNormalize("https://EXAMPLE.com:443/path?q=1#fragment", out var normalized) && normalized!.AbsoluteUri == "https://example.com/path?q=1#fragment", "normalize host preserve URL provenance");
Check(RoutingEngine.Resolve(capture, config).Destination?.Id == "a", "exact host route");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://sub.example.com/" }, config).Destination?.Id == "a", "subdomain route");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://evil-example.com/" }, config).Status == RoutingStatus.NeedsDestination, "host boundary prevents suffix spoof");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://elsewhere.test/", FrameUrl = "https://example.com/" }, config).Destination?.Id == "a", "frame host used for routing");
Check(RoutingEngine.Resolve(capture, config with { Rules = [new("r1", "example.com", true, "a"), new("r2", "example.com", false, "b")] }).Destination?.Id == "a", "first ordered route wins overlap");
Check(RoutingEngine.Resolve(capture, config, "b").Destination?.Id == "b", "explicit configured choice");
Check(RoutingEngine.Resolve(capture, config, "../../outside").Status == RoutingStatus.Rejected, "unconfigured destination rejected");
Check(RoutingEngine.Resolve(capture, config with { Destinations = [destinations[0], destinations[0]] }).ErrorCode == "invalid_configuration", "duplicate destination rejected");
Check(CapturePolicy.Validate(capture with { Text = " " }) == "invalid_text", "empty capture rejected");
Check(CapturePolicy.Validate(capture with { Text = new string('a', CapturePolicy.MaxTextLength + 1) }) == "invalid_text", "oversized capture rejected");
var rendered = QuoteRenderer.Render(capture);
Check(rendered.StartsWith("> First\n> &lt;script&gt;x&lt;/script&gt; \\!\\[\\[secret\\]\\]\n> \n> \\# Heading\n"), "quote escapes active markup and every line");
Check(rendered.Contains("Source: [A \\[title\\]](<https://example.com/article>)"), "source title escaped");
Check(QuoteRenderer.Render(capture with { FrameUrl = "https://frame.test/" }).Contains("Frame: <https://frame.test/>"), "frame provenance retained");
Check(RoutingEngine.Resolve(capture with { FrameUrl = "about:blank" }, config).Status == RoutingStatus.NeedsDestination, "opaque frame does not inherit page host");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://wiki.example.com/" }, config with { Rules = [new("wiki", "wiki.example.com", false, "b"), new("broad", "example.com", true, "a")] }).Destination?.Id == "b", "exact wiki rule before broad rule");
Check(rendered.Contains("Captured: 2026-09-07T12:00:00.0000000+00:00"), "timestamp invariant UTC");
// Golden characterization (redesign Phase 1): whole rendered entries are byte-stable.
// A mismatch here is a persisted-format change, never a re-baseline without owner review.
const string goldenQuoteBody = "> First\n> &lt;script&gt;x&lt;/script&gt; \\!\\[\\[secret\\]\\]\n> \n> \\# Heading\n\n";
Check(rendered == goldenQuoteBody + "Source: [A \\[title\\]](<https://example.com/article>)\nCaptured: 2026-09-07T12:00:00.0000000+00:00\n", "golden quote rendering is byte-stable");
Check(QuoteRenderer.Render(capture with { Title = "", FrameUrl = "https://frame.test/" }) == goldenQuoteBody + "Source: [example\\.com](<https://example.com/article>)\nFrame: <https://frame.test/>\nCaptured: 2026-09-07T12:00:00.0000000+00:00\n", "golden quote rendering with host fallback and frame is byte-stable");
// Golden routing corpus (redesign Phase 1): one table pins every routing outcome class
// so a later CompiledConfiguration/validator consolidation can prove equivalence.
var corpusConfig = new AppConfiguration(1, 1, destinations, [
    new("r-idn", "bücher.example", false, "a"),
    new("r-exact", "wiki.example.com", false, "b"),
    new("r-broad", "example.com", true, "a"),
    new("r-off", "disabled.test", true, "b", Enabled: false)], null);
var routingCorpus = new (string Name, CapturePayload Capture, AppConfiguration Config, string? Explicit)[]
{
    ("exact host", capture with { PageUrl = "https://example.com/x", FrameUrl = null }, corpusConfig, null),
    ("upper-case host", capture with { PageUrl = "https://EXAMPLE.com/", FrameUrl = null }, corpusConfig, null),
    ("subdomain", capture with { PageUrl = "https://news.example.com/", FrameUrl = null }, corpusConfig, null),
    ("exact rule before broad", capture with { PageUrl = "https://wiki.example.com/", FrameUrl = null }, corpusConfig, null),
    ("below exact-only rule", capture with { PageUrl = "https://x.wiki.example.com/", FrameUrl = null }, corpusConfig, null),
    ("internationalized host", capture with { PageUrl = "https://bücher.example/", FrameUrl = null }, corpusConfig, null),
    ("suffix spoof", capture with { PageUrl = "https://evil-example.com/", FrameUrl = null }, corpusConfig, null),
    ("disabled rule", capture with { PageUrl = "https://disabled.test/", FrameUrl = null }, corpusConfig, null),
    ("frame host routes", capture with { PageUrl = "https://elsewhere.test/", FrameUrl = "https://example.com/" }, corpusConfig, null),
    ("opaque frame", capture with { PageUrl = "https://example.com/", FrameUrl = "about:blank" }, corpusConfig, null),
    ("explicit choice", capture with { PageUrl = "https://example.com/", FrameUrl = null }, corpusConfig, "b"),
    ("explicit unknown", capture with { PageUrl = "https://example.com/", FrameUrl = null }, corpusConfig, "../../outside"),
    ("default fallback", capture with { PageUrl = "https://elsewhere.test/", FrameUrl = null }, corpusConfig with { DefaultDestinationId = "b" }, null),
    ("invalid capture", capture with { Text = " ", FrameUrl = null }, corpusConfig, null),
    ("invalid configuration", capture with { FrameUrl = null }, corpusConfig with { DefaultDestinationId = "missing" }, null),
};
var routingActual = string.Join("\n", routingCorpus.Select(c =>
{
    var d = RoutingEngine.Resolve(c.Capture, c.Config, c.Explicit);
    return $"{c.Name}|{d.Status}|{d.Destination?.Id ?? "-"}|{d.MatchedRuleId ?? "-"}|{d.ErrorCode ?? "-"}";
}));
const string routingGolden =
    "exact host|Resolved|a|r-broad|-\n" +
    "upper-case host|Resolved|a|r-broad|-\n" +
    "subdomain|Resolved|a|r-broad|-\n" +
    "exact rule before broad|Resolved|b|r-exact|-\n" +
    "below exact-only rule|Resolved|a|r-broad|-\n" +
    "internationalized host|Resolved|a|r-idn|-\n" +
    "suffix spoof|NeedsDestination|-|-|-\n" +
    "disabled rule|NeedsDestination|-|-|-\n" +
    "frame host routes|Resolved|a|r-broad|-\n" +
    "opaque frame|NeedsDestination|-|-|-\n" +
    "explicit choice|Resolved|b|-|-\n" +
    "explicit unknown|Rejected|-|-|unknown_destination\n" +
    "default fallback|Resolved|b|-|-\n" +
    "invalid capture|Rejected|-|-|invalid_text\n" +
    "invalid configuration|Rejected|-|-|invalid_configuration";
if (routingActual != routingGolden) Console.Error.WriteLine("Routing corpus mismatch; actual:\n" + routingActual);
Check(routingActual == routingGolden, "golden routing corpus outcomes are stable");
// Error-code registry (redesign Phase 2): one closed catalog; every constant is listed,
// unique and wire-safe, and the Core lower-case codes map onto it when upper-cased.
var catalogConstants = typeof(ErrorCodes).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
    .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToArray();
Check(catalogConstants.Length > 0 && catalogConstants.Order(StringComparer.Ordinal).SequenceEqual(ErrorCodes.All.Order(StringComparer.Ordinal))
    && ErrorCodes.All.Distinct(StringComparer.Ordinal).Count() == ErrorCodes.All.Count
    && ErrorCodes.All.All(c => c.Length <= Limits.MaxErrorCodeChars && c.All(ch => ch is >= 'A' and <= 'Z' or >= '0' and <= '9' or '_')),
    "error code catalog lists every constant once and each is wire-safe");
// Derive Core's codes from behaviour: drive every validation and routing refusal, then
// require the upper-cased form (what NativeSession puts on the wire) to be in the catalog.
var coreRaised = new[]
{
    CapturePolicy.Validate(null), CapturePolicy.Validate(capture with { OperationId = Guid.Empty }),
    CapturePolicy.Validate(capture with { Text = " " }), CapturePolicy.Validate(capture with { Title = null! }),
    CapturePolicy.Validate(capture with { PageUrl = "file:///x" }), CapturePolicy.Validate(capture with { FrameUrl = "https://x/\n" }),
    CapturePolicy.Validate(capture with { CapturedAt = default }),
    RoutingEngine.Resolve(capture, config with { DefaultDestinationId = "missing" }).ErrorCode,
    RoutingEngine.Resolve(capture, config, "absent").ErrorCode,
}.Distinct().ToArray();
Check(coreRaised.Length == 8 && coreRaised.All(c => c is not null && ErrorCodes.All.Contains(c.ToUpperInvariant())),
    "every core validation and routing code maps onto the catalog when upper-cased");
var sourceIdentity = SourceIdentity.FromUrl("https://EXAMPLE.com:443/article?q=one#first");
Check(sourceIdentity == SourceIdentity.FromUrl("https://example.com/article?q=one#second"), "source identity normalizes host/default port and excludes fragment");
Check(sourceIdentity.Key != SourceIdentity.FromUrl("https://example.com/article?q=two").Key, "source identity preserves query values");
Check(SourceIdentity.FromUrl("https://example.com/?a=1&b=2").Key != SourceIdentity.FromUrl("https://example.com/?b=2&a=1").Key, "source identity preserves query ordering");
Check(SourceIdentity.FromUrl("https://example.com/Article").Key != SourceIdentity.FromUrl("https://example.com/article").Key, "source identity preserves path case");
Check(SourceIdentity.FromUrl("http://example.com/article").Key != SourceIdentity.FromUrl("https://example.com/article").Key, "source identity preserves scheme");
Check(sourceIdentity.Version == 1 && sourceIdentity.Key.Length == 64 && sourceIdentity.Key.All(c => "0123456789abcdef".Contains(c)), "source identity produces versioned path-safe digest");
bool invalidSourceRejected = false;
try { SourceIdentity.FromUrl("file:///private"); } catch (ArgumentException) { invalidSourceRejected = true; }
Check(invalidSourceRejected, "source identity refuses non-web source");
Check(RoutingEngine.Resolve(capture, config).MatchedRuleId == "r1", "routing preview reports the actual matching rule");
Check(RoutingEngine.Resolve(capture, config, "b").MatchedRuleId is null, "explicit choice does not falsely claim a matched rule");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://other.test/" }, config with { DefaultDestinationId = "b" }).MatchedRuleId is null, "default route does not falsely claim a matched rule");
foreach (var (input, host) in new[] { (" EXAMPLE.COM. ", "example.com"), ("https://EXAMPLE.com:443/article?q=1#section", "example.com"), ("bücher.example", "xn--bcher-kva.example") })
    Check(RoutingEngine.TryParseRuleHost(input, out var actual) && actual == host, "rule entry normalizes a valid domain or page address");
foreach (var invalid in new[] { "javascript:alert(1)", "https://user:password@example.com/", "*.example.com", "example.com/path", "exa mple.com", "example.com\n", "file:///C:/note", "" })
    Check(!RoutingEngine.TryParseRuleHost(invalid, out _), "rule entry refuses unsafe or ambiguous input");
Check(RoutingEngine.Resolve(capture, config).ReasonCode == "RULE_MATCH", "rule match reports RULE_MATCH reason code");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://other.test/" }, config with { DefaultDestinationId = "b" }).ReasonCode == "DEFAULT", "default fallback reports DEFAULT reason code");
Check(RoutingEngine.Resolve(capture with { PageUrl = "https://other.test/" }, config).ReasonCode == "NEEDS_CHOICE", "unmatched route without default reports NEEDS_CHOICE reason code");
Check(RoutingEngine.Resolve(capture with { PageUrl = "file:///x" }, config).ReasonCode == "INVALID_URL", "invalid page URL reports INVALID_URL reason code");
Check(RoutingEngine.Resolve(capture with { Text = " " }, config).ReasonCode == "INVALID_CAPTURE", "invalid capture text reports INVALID_CAPTURE reason code");
Check(RoutingEngine.Resolve(capture, config, "absent").ReasonCode == "UNKNOWN_PROFILE", "unknown explicit destination reports UNKNOWN_PROFILE reason code");
Check(RoutingEngine.Resolve(capture, config with { DefaultDestinationId = "absent" }).ReasonCode == "CONFIG_INVALID", "invalid config reports CONFIG_INVALID reason code");
Check(RoutingEngine.Resolve(capture, config, "b").ReasonCode == "EXPLICIT_CHOICE", "explicit choice reports EXPLICIT_CHOICE reason code");
Check(RoutingEngine.Resolve(capture, config with { Rules = [new("r1", "example.com", true, "a"), new("r2", "EXAMPLE.COM.", true, "b")] }) is { Status: RoutingStatus.Rejected, ErrorCode: "invalid_configuration", ReasonCode: "CONFIG_INVALID" },
    "duplicate canonical rule predicates are rejected by routing engine");
Check(RoutingEngine.Resolve(capture, config with { Rules = [new("r1", "bücher.example", false, "a"), new("r2", "xn--bcher-kva.example", false, "b")] }) is { Status: RoutingStatus.Rejected, ErrorCode: "invalid_configuration", ReasonCode: "CONFIG_INVALID" },
    "duplicate IDN rule predicates are rejected by routing engine");
var desktopRendered = QuoteRenderer.RenderDesktop("Line 1\r\n<script>x</script> [[link]]", "My [Note]", DateTimeOffset.Parse("2026-11-26T12:00:00Z"));
Check(desktopRendered == "> Line 1\n> &lt;script&gt;x&lt;/script&gt; \\[\\[link\\]\\]\n\nSource: My \\[Note\\] (Desktop quick capture)\nCaptured: 2026-11-26T12:00:00.0000000+00:00\n",
    "desktop quick capture rendering escapes markup and records clean local provenance");
var desktopUntitled = QuoteRenderer.RenderDesktop("Body", "", DateTimeOffset.Parse("2026-11-26T12:00:00Z"));
Check(desktopUntitled == "> Body\n\nSource: Desktop quick capture\nCaptured: 2026-11-26T12:00:00.0000000+00:00\n",
    "desktop quick capture without title uses clean untitled local provenance");
Check(CapturePolicy.Validate(capture with { PageUrl = "" }) == "invalid_page_url", "web capture policy remains strict when page URL is omitted");
Check(RoutingEngine.WouldDuplicatePredicate(config.Rules, "https://EXAMPLE.COM./path", true), "WouldDuplicatePredicate detects canonical URL duplicate");
Check(!RoutingEngine.WouldDuplicatePredicate(config.Rules, "example.com", false), "WouldDuplicatePredicate permits distinct IncludeSubdomains setting");
Check(!RoutingEngine.WouldDuplicatePredicate(config.Rules, "example.com", true, ignoreRuleId: "r1"), "WouldDuplicatePredicate ignores the edited rule itself");
Console.WriteLine($"{count} core checks passed.");


