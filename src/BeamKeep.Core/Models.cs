namespace BeamKeep.Core;

public sealed record CapturePayload(Guid OperationId, string Text, string PageUrl, string? FrameUrl, string Title, DateTimeOffset CapturedAt);
public sealed record DestinationProfile(string Id, string Label, string AdapterId = "markdown", string Mode = "create");
public sealed record RoutingRule(string Id, string Host, bool IncludeSubdomains, string DestinationId, bool Enabled = true);
public sealed record AppConfiguration(int SchemaVersion, int Revision, IReadOnlyList<DestinationProfile> Destinations, IReadOnlyList<RoutingRule> Rules, string? DefaultDestinationId);
public enum RoutingStatus { Resolved, NeedsDestination, Rejected }
public sealed record RoutingDecision(RoutingStatus Status, DestinationProfile? Destination = null, string? ErrorCode = null, string? MatchedRuleId = null, string? ReasonCode = null);
public sealed record DestinationSummary(string Id, string Label);
public sealed record NativeRequest(int ProtocolVersion, Guid RequestId, string Operation, CapturePayload? Capture = null, string? DestinationId = null, Guid? OperationId = null);
public sealed record NativeResponse(int ProtocolVersion, Guid RequestId, string Status, string? ErrorCode = null, string? DestinationLabel = null, Guid? OperationId = null, IReadOnlyList<DestinationSummary>? Destinations = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? EvidenceScope = null);
