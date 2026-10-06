namespace BeamKeep.Core;

// Wire and persisted values for native protocol v1 and journal records. Never rename:
// the extension, saved receipts and recovery lookups compare these exact strings.
public static class ProtocolStatus
{
    public const string Ready = "ready";
    public const string NeedsDestination = "needsDestination";
    public const string Confirmed = "confirmed";
    public const string Rejected = "rejected";
    public const string Partial = "partial";
    public const string Unknown = "unknown";
}

// Shared bounds. The extension mirrors the capture and response limits; the
// cross-language corpus in contracts/native-protocol-v1 keeps both sides equal.
public static class Limits
{
    public const int MaxCaptureTextChars = 100_000;
    public const int MaxSelectionUtf8Bytes = 262_144;
    public const int MaxTitleChars = 2048;
    public const int MaxUrlChars = 8192;
    public const int MaxRenderedCaptureBytes = 2_097_152;
    public const int MaxDestinations = 100;
    public const int MaxRules = 1000;
    public const int MaxDestinationIdChars = 100;
    public const int MaxDestinationLabelChars = 200;
    public const int MaxErrorCodeChars = 100;
}
