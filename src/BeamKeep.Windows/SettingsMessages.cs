using BeamKeep.Core;

namespace BeamKeep.Windows;

// One table of settings-app error text keyed by ErrorCodes (redesign Phase 2, D17 registry).
// Messages hold only fixed wording: never a path, URL, title, label or captured text.
public static class SettingsMessages
{
    const string Unreadable = "Saved settings changed and can no longer be read. Nothing was overwritten. Reload settings or see Help and recovery.";

    public const string SaveFailed = "Settings could not be saved. Your last saved settings remain active. Check folder access and available disk space.";
    public const string DestinationCheckFailed = "The destination could not be checked. Check its location and permissions, then try again.";
    public const string DestinationAuthorizationFailed = "This destination could not be authorized. Check its location and local permissions, then choose it again.";

    public static string SaveRefused(string code, bool canSave) => code switch
    {
        ErrorCodes.ConfigurationChanged => "Another settings window saved first. Reload settings, then apply your change again. Nothing was overwritten.",
        ErrorCodes.ConfigurationUnreadable => Unreadable,
        ErrorCodes.ConfigurationBusy => "Another window is saving. Wait briefly, then try again.",
        ErrorCodes.ConfigurationTooLarge => "These settings are too large. Shorten names or reduce rules before trying again.",
        ErrorCodes.InvalidConfiguration => canSave ? "Check names and domains. You can have up to 100 destinations and 1,000 rules." : "Saving is disabled until valid settings can be loaded. See Help and recovery.",
        _ => "Settings could not be saved. Check local folder access and available disk space. Your last saved settings remain active."
    };

    // Any other undo failure, coded or not, uses the general text.
    public static string UndoRefused(string? code) => code switch
    {
        ErrorCodes.ConfigurationChanged => "Another window saved first. Reload settings before changing anything. Nothing was overwritten.",
        ErrorCodes.ConfigurationUnreadable => Unreadable,
        _ => "The change could not be undone. Current settings and notes were preserved."
    };

    public static string DestinationCheckRefused(string code) => code switch
    {
        ErrorCodes.DestinationBusy => "The note is busy. Wait for your editor to finish saving, then check again.",
        ErrorCodes.InvalidNoteEncoding => "The note is not UTF-8 text. Save a UTF-8 copy and choose it again.",
        ErrorCodes.NoteTooLarge => "The note exceeds 16 MiB. Choose a smaller note.",
        _ => "The destination is unavailable or unsupported. Check that it exists and is a normal local folder or note."
    };

    public static string DestinationAuthorizationRefused(string code) => code switch
    {
        ErrorCodes.InvalidNoteEncoding => "This note is not UTF-8 text. Save a UTF-8 Markdown copy, then choose it again. Nothing was changed.",
        ErrorCodes.NoteTooLarge => "This note exceeds 16 MiB. Choose a smaller note. Nothing was changed.",
        ErrorCodes.DestinationBusy => "The note is busy. Wait for your editor to finish saving, then choose it again.",
        _ => "Choose an existing local NTFS folder or UTF-8 .md note inside the vault, without links or cloud placeholders. Check local permissions."
    };
}
