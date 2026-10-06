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
Console.WriteLine($"{count} core checks passed.");


