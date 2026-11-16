namespace BeamKeep.Core;

// Closed catalog of error codes (redesign Phase 2; D17 registry, D18 closed world).
// Values are protocol v1 wire values or persisted journal values unless docs/production-plan/
// ERROR_CODE_INVENTORY.md marks them app-only. Never rename a value: the extension, saved
// receipts and recovery lookups compare these exact strings. Core validation codes are lower
// case in RoutingEngine/CapturePolicy and become wire codes through ToUpperInvariant.
public static class ErrorCodes
{
    public const string ConfigurationBusy = "CONFIGURATION_BUSY";
    public const string ConfigurationChanged = "CONFIGURATION_CHANGED";
    public const string ConfigurationTooLarge = "CONFIGURATION_TOO_LARGE";
    public const string ConfigurationUnreadable = "CONFIGURATION_UNREADABLE";
    public const string DeliveryInterrupted = "DELIVERY_INTERRUPTED";
    public const string DestinationBusy = "DESTINATION_BUSY";
    public const string DestinationChanged = "DESTINATION_CHANGED";
    public const string DestinationIoError = "DESTINATION_IO_ERROR";
    public const string DestinationUnavailable = "DESTINATION_UNAVAILABLE";
    public const string DiskFull = "DISK_FULL";
    public const string InvalidCapture = "INVALID_CAPTURE";
    public const string InvalidConfiguration = "INVALID_CONFIGURATION";
    public const string InvalidFrameUrl = "INVALID_FRAME_URL";
    public const string InvalidMessage = "INVALID_MESSAGE";
    public const string InvalidMessageSize = "INVALID_MESSAGE_SIZE";
    public const string InvalidNoteEncoding = "INVALID_NOTE_ENCODING";
    public const string InvalidPageUrl = "INVALID_PAGE_URL";
    public const string InvalidRequestId = "INVALID_REQUEST_ID";
    public const string InvalidText = "INVALID_TEXT";
    public const string InvalidTimestamp = "INVALID_TIMESTAMP";
    public const string InvalidTitle = "INVALID_TITLE";
    public const string JournalBusy = "JOURNAL_BUSY";
    public const string JournalFull = "JOURNAL_FULL";
    public const string JournalUnavailable = "JOURNAL_UNAVAILABLE";
    public const string ManagedNoteChanged = "MANAGED_NOTE_CHANGED";
    public const string ManagedNoteIncomplete = "MANAGED_NOTE_INCOMPLETE";
    public const string ManagedNoteTooLarge = "MANAGED_NOTE_TOO_LARGE";
    public const string NoteTooLarge = "NOTE_TOO_LARGE";
    public const string NoRoute = "NO_ROUTE";
    public const string NoUndo = "NO_UNDO";
    public const string OperationAlreadyExists = "OPERATION_ALREADY_EXISTS";
    public const string OperationIdReused = "OPERATION_ID_REUSED";
    public const string OperationInterrupted = "OPERATION_INTERRUPTED";
    public const string OperationNotFound = "OPERATION_NOT_FOUND";
    public const string PermissionDenied = "PERMISSION_DENIED";
    public const string SelectionTooLarge = "SELECTION_TOO_LARGE";
    public const string SetupRequired = "SETUP_REQUIRED";
    public const string UnknownDestination = "UNKNOWN_DESTINATION";
    public const string UnknownOperation = "UNKNOWN_OPERATION";
    public const string UnsafeDestination = "UNSAFE_DESTINATION";
    public const string UnsupportedAdapter = "UNSUPPORTED_ADAPTER";
    public const string UnsupportedAppendSource = "UNSUPPORTED_APPEND_SOURCE";
    public const string UnsupportedFilesystem = "UNSUPPORTED_FILESYSTEM";
    public const string UnsupportedProtocol = "UNSUPPORTED_PROTOCOL";
    public const string UnsupportedReparsePoint = "UNSUPPORTED_REPARSE_POINT";
    public const string UnsupportedWriteMode = "UNSUPPORTED_WRITE_MODE";
    public const string WriteVerificationFailed = "WRITE_VERIFICATION_FAILED";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        ConfigurationBusy,
        ConfigurationChanged,
        ConfigurationTooLarge,
        ConfigurationUnreadable,
        DeliveryInterrupted,
        DestinationBusy,
        DestinationChanged,
        DestinationIoError,
        DestinationUnavailable,
        DiskFull,
        InvalidCapture,
        InvalidConfiguration,
        InvalidFrameUrl,
        InvalidMessage,
        InvalidMessageSize,
        InvalidNoteEncoding,
        InvalidPageUrl,
        InvalidRequestId,
        InvalidText,
        InvalidTimestamp,
        InvalidTitle,
        JournalBusy,
        JournalFull,
        JournalUnavailable,
        ManagedNoteChanged,
        ManagedNoteIncomplete,
        ManagedNoteTooLarge,
        NoteTooLarge,
        NoRoute,
        NoUndo,
        OperationAlreadyExists,
        OperationIdReused,
        OperationInterrupted,
        OperationNotFound,
        PermissionDenied,
        SelectionTooLarge,
        SetupRequired,
        UnknownDestination,
        UnknownOperation,
        UnsafeDestination,
        UnsupportedAdapter,
        UnsupportedAppendSource,
        UnsupportedFilesystem,
        UnsupportedProtocol,
        UnsupportedReparsePoint,
        UnsupportedWriteMode,
        WriteVerificationFailed,
    });
}
