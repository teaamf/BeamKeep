using System.Windows;
using System.Windows.Controls;
using BeamKeep.Windows;

namespace BeamKeep.App;

public sealed partial class SettingsWindow
{
    void Overview()
    {
        Heading("From page to note");
        content.Children.Add(Ui.Flow((Symbol.Selection, "Select"), (Symbol.Folder, "Choose"), (Symbol.Note, "Keep")));
        var summary = new StackPanel();
        bool empty = Config.Routing.Destinations.Count == 0;
        string defaultName = Config.Routing.Destinations.FirstOrDefault(d => d.Id == Config.Routing.DefaultDestinationId)?.Label ?? "Choose each time";
        summary.Children.Add(Ui.Text(empty ? "Where to?" : defaultName, 22, true));
        if (!empty) summary.Children.Add(Ui.Text($"{Config.Routing.Destinations.Count} places · {Config.Routing.Rules.Count(r => r.Enabled)} rules", 12, muted: true));
        summary.Children.Add(Ui.Actions(Ui.IconAction(empty ? Symbol.Add : Symbol.Folder, empty ? "Add a place" : "Manage destinations", () => Navigate(SettingsPage.Destinations), empty ? "_Add a place" : "_Places", true), Ui.IconAction(Symbol.Link, "Browser setup", () => Navigate(SettingsPage.Browser), "_Connect browser")));
        content.Children.Add(Ui.Section(summary));
        content.Children.Add(Ui.Text("Select → Right-click → BeamKeep", 18, true));
        content.Children.Add(Ui.Text("Ctrl + Shift + Y", 14, muted: true));
        content.Children.Add(Ui.Disclosure("How it works", Ui.Text("A place is a local folder or note. Rules send websites to a place automatically. Your note app reads the Markdown files. Open the extension to see the save result. Each saved passage records the page's full web address, including any search terms or IDs after a \"?\".", 13, muted: true)));
    }

    void Browser()
    {
        Heading("Connect browser");
        content.Children.Add(Ui.Flow((Symbol.Globe, "Chrome / Edge"), (Symbol.Link, "BeamKeep"), (Symbol.Note, "Your notes")));
        content.Children.Add(Ui.Text("Select → Right-click → BeamKeep", 18, true));
        content.Children.Add(Ui.Text("Ctrl + Shift + Y", 14, muted: true));
        content.Children.Add(Ui.Actions(Ui.IconAction(Symbol.Folder, "Manage destinations", () => Navigate(SettingsPage.Destinations), "Places", true), Ui.IconAction(Symbol.Help, "Help and recovery", () => Navigate(SettingsPage.Help), "Help")));
        var setup = new StackPanel();
        setup.Children.Add(Ui.Text("1  Build and register", 16, true));
        setup.Children.Add(Ui.Text("Follow Build and check in the README, then run register-dev-host.ps1. Keep the package at its registered path.", 13, muted: true));
        setup.Children.Add(Ui.Text("2  Load extension", 16, true));
        setup.Children.Add(Ui.Text("In Chrome or Edge Extensions, enable Developer mode and load extension/dist. Its development ID matches the registration script.", 13, muted: true));
        setup.Children.Add(Ui.Text("3  Check connection", 16, true));
        setup.Children.Add(Ui.Text("Open the BeamKeep extension and choose Connect. Then capture a short passage and open its note. A connection check does not test writing.", 13, muted: true));
        content.Children.Add(Ui.Disclosure("Setup steps · Developer build", setup));
        content.Children.Add(Ui.Disclosure("Shortcuts and limits", Ui.Text("For a passage in an embedded frame, use right-click. Change conflicting shortcuts in your browser's extension shortcuts. No account is required. Destination paths stay on this computer. Stable Chrome/Edge and cloud sync qualification remain separate work.", 13, muted: true)));
    }

    void Help()
    {
        Heading("Save results");
        foreach (var (icon, title, message) in new[] {
            (Symbol.Check, "Saved locally", "Local write verified. Sync is not checked."),
            (Symbol.Warning, "Not saved", "Fix the destination, then capture again."),
            (Symbol.Question, "Check your note", "Unknown or partial save. Open the note before capturing again.") })
        {
            var row = new StackPanel();
            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(Ui.Icon(icon, 26));
            var label = Ui.Text(title, 18, true); label.Margin = new Thickness(12, 0, 0, 8); header.Children.Add(label);
            row.Children.Add(header); row.Children.Add(Ui.Text(message, 13, muted: true)); content.Children.Add(Ui.Section(row));
        }
        content.Children.Add(Ui.Disclosure("Check last save", Ui.Text("Use Check last save in the extension. It reads the original local receipt without resending the passage. It does not confirm later note edits or remote sync. If uncertain, inspect the note; BeamKeep never retries an uncertain write automatically.", 13, muted: true)));
        var modes = new StackPanel();
        foreach (var mode in WriteModes.Options) { modes.Children.Add(Ui.Text(mode.Label, 16, true)); modes.Children.Add(Ui.Text(mode.Description + " " + mode.Detail, 13, muted: true)); }
        content.Children.Add(Ui.Disclosure("Save modes", modes));
        content.Children.Add(Ui.Disclosure("Places and settings", Ui.Text("Rules run top to bottom; the first enabled match wins. Then the default applies, or the browser asks you to choose. A choice expires after two minutes. Check destination inspects reachability and folder identity without writing. If a folder or note moves, add it again and update its rules. Remove preserves notes. Undo restores this window's settings changes; Reload clears undo history. Stale changes cannot overwrite another window's settings.", 13, muted: true)));
        content.Children.Add(Ui.Disclosure("Supported folders", Ui.Text("Use ordinary local NTFS folders. Network shares, symbolic links, junctions and cloud reparse folders are not supported. Existing notes must be UTF-8 .md files with one link. Obsidian Sync and OneDrive are not qualified.", 13, muted: true)));
        content.Children.Add(Ui.Disclosure("Recovery files", Ui.Text(store.ConfigurationPath, 12, muted: true), Ui.Text("Preserve this directory while investigating settings failures. A .previous snapshot may exist; automatic restoration is not implemented. Retain operations-v1 and append-operations to prevent duplicate writes. Recovery records contain IDs and keyed fingerprints, not passages or URLs. New delivery stops at 50,000 operations. Do not delete records to bypass the limit; safe compaction is not implemented.", 13, muted: true)));
    }
}
