using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using BeamKeep.Core;
using BeamKeep.Windows;

namespace BeamKeep.App;

public sealed partial class SettingsWindow
{
    BrowserReadinessReport? lastBrowserReport;

    void Overview()
    {
        Heading("From page to note");
        content.Children.Add(Ui.Flow((Symbol.Selection, "Select"), (Symbol.Folder, "Choose"), (Symbol.Note, "Keep")));
        if (editor.LoadError is not null)
        {
            AddCorruptSettingsBanner();
        }
        else
        {
            var summary = new StackPanel();
            bool empty = Config.Routing.Destinations.Count == 0;
            string defaultName = Config.Routing.Destinations.FirstOrDefault(d => d.Id == Config.Routing.DefaultDestinationId)?.Label ?? "Choose each time";
            summary.Children.Add(Ui.Text(empty ? "Where to?" : defaultName, 22, true));
            int placeCount = Config.Routing.Destinations.Count;
            int ruleCount = Config.Routing.Rules.Count(r => r.Enabled);
            string placeWord = placeCount == 1 ? "place" : "places";
            string ruleWord = ruleCount == 1 ? "rule" : "rules";
            if (!empty) summary.Children.Add(Ui.Text($"{placeCount} {placeWord} · {ruleCount} {ruleWord}", 12, muted: true));
            summary.Children.Add(Ui.Actions(Ui.IconAction(empty ? Symbol.Add : Symbol.Folder, empty ? "Add a place" : "Manage destinations", () => Navigate(SettingsPage.Destinations), empty ? "_Add a place" : "_Places", true), Ui.IconAction(Symbol.Link, "Browser setup", () => Navigate(SettingsPage.Browser), "_Connect browser")));
            content.Children.Add(Ui.Section(summary));
        }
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
        var readinessSection = new StackPanel();
        readinessSection.Children.Add(Ui.Text("Host and browser readiness", 18, true));
        readinessSection.Children.Add(Ui.Text("Reads per-user Chrome and Edge native-host registration without changing registry keys or browser profiles, then tests the host handshake.", 13, muted: true));
        var readinessFeedback = Ui.Feedback(readinessSection);
        readinessFeedback.Tag = "browser:feedback";
        var chromeLine = Ui.Text("", 13, muted: true);
        var edgeLine = Ui.Text("", 13, muted: true);
        chromeLine.Margin = new Thickness(0, 2, 0, 2);
        edgeLine.Margin = new Thickness(0, 0, 0, 6);
        chromeLine.Visibility = Visibility.Collapsed;
        edgeLine.Visibility = Visibility.Collapsed;
        void ShowReport(BrowserReadinessReport report)
        {
            bool anyReady = report.Chrome.Ready || report.Edge.Ready;
            readinessFeedback.Text = report.Summary;
            readinessFeedback.Visibility = Visibility.Visible;
            readinessFeedback.Foreground = !anyReady && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted;
            chromeLine.Text = $"{report.Chrome.BrowserName}: {report.Chrome.StatusText}";
            edgeLine.Text = $"{report.Edge.BrowserName}: {report.Edge.StatusText}";
            chromeLine.Visibility = Visibility.Visible;
            edgeLine.Visibility = Visibility.Visible;
        }
        if (browserCheckInFlight)
        {
            readinessFeedback.Text = "Checking browser setup…";
            readinessFeedback.Visibility = Visibility.Visible;
            readinessFeedback.Foreground = Ui.Muted;
        }
        else if (browserCheckError is not null)
        {
            Ui.Error(readinessFeedback, browserCheckError);
        }
        else if (lastBrowserReport is not null)
        {
            ShowReport(lastBrowserReport);
        }
        readinessSection.Children.Add(chromeLine);
        readinessSection.Children.Add(edgeLine);
        Button? checkBrowserButton = null;
        checkBrowserButton = Ui.Action("Check _browser setup", async () =>
        {
            if (browserCheckInFlight) return;
            browserCheckInFlight = true;
            browserCheckError = null;
            checkBrowserButton!.IsEnabled = false;
            readinessFeedback.Visibility = Visibility.Visible;
            readinessFeedback.Foreground = Ui.Muted;
            readinessFeedback.Text = "Checking browser setup…";
            Ui.Announce(readinessFeedback);
            chromeLine.Visibility = Visibility.Collapsed;
            edgeLine.Visibility = Visibility.Collapsed;
            long started = Stopwatch.GetTimestamp();
            try
            {
                var report = await checkBrowserSetup();
                lastBrowserReport = report;
                browserCheckError = null;
                Notify(report.Summary);
            }
            catch (Exception ex)
            {
                DiagnosticLog.Record(store.DataDirectory, "app", "browser.check-failed", durationMs: ElapsedMs(started), detailCode: ex is BeamKeepException bk ? bk.Code : null);
                browserCheckError = "Browser setup could not be checked.";
                Notify("Browser setup could not be checked.", true);
            }
            finally
            {
                browserCheckInFlight = false;
                if (page == SettingsPage.Browser) Render();
            }
        }, true);
        checkBrowserButton.IsEnabled = !browserCheckInFlight;
        System.Windows.Automation.AutomationProperties.SetName(checkBrowserButton, "Check browser setup");
        checkBrowserButton.Tag = "browser:check";
        readinessSection.Children.Add(Ui.Actions(checkBrowserButton));
        content.Children.Add(Ui.Section(readinessSection));
        content.Children.Add(Ui.Actions(Ui.IconAction(Symbol.Folder, "Manage destinations", () => Navigate(SettingsPage.Destinations), "Places", false), Ui.IconAction(Symbol.Help, "Help and recovery", () => Navigate(SettingsPage.Help), "Help")));
        var (isInstalledLayout, extensionPath) = ResolveExtensionLayout();
        var setup = new StackPanel();
        if (isInstalledLayout)
        {
            setup.Children.Add(Ui.Text("1  Host registered by installer", 16, true));
            setup.Children.Add(Ui.Text("The installer registers Chrome and Edge native messaging for your Windows user account automatically. Use Check browser setup above to confirm.", 13, muted: true));
            setup.Children.Add(Ui.Text("2  Load installed extension", 16, true));
            setup.Children.Add(Ui.Text($"In Chrome or Edge Extensions, enable Developer mode and choose Load unpacked on:\n{extensionPath}", 13, muted: true));
        }
        else
        {
            setup.Children.Add(Ui.Text("1  Build and register", 16, true));
            setup.Children.Add(Ui.Text("Follow Build and check in the README, re-run package.ps1 when testing packaged host changes, and run register-dev-host.ps1.", 13, muted: true));
            setup.Children.Add(Ui.Text("2  Load extension", 16, true));
            setup.Children.Add(Ui.Text($"In Chrome or Edge Extensions, enable Developer mode and load:\n{extensionPath}", 13, muted: true));
        }
        var copyExtPath = Ui.Action("Copy extension _path", () =>
        {
            TrySetClipboardText(extensionPath, "Extension folder path copied");
        });
        copyExtPath.Tag = "browser:copyExtensionPath";
        setup.Children.Add(Ui.Actions(copyExtPath));
        setup.Children.Add(Ui.Text("3  Check connection", 16, true));
        setup.Children.Add(Ui.Text("Open the BeamKeep extension and choose Connect. Then capture a short passage and open its note. A connection check does not test writing.", 13, muted: true));
        content.Children.Add(Ui.Disclosure(isInstalledLayout ? "Setup steps · Installed app" : "Setup steps · Developer build", setup));
        content.Children.Add(Ui.Disclosure("Shortcuts and limits", Ui.Text("For a passage in an embedded frame, use right-click. Change conflicting shortcuts in your browser's extension shortcuts. No account is required. Destination paths stay on this computer. Stable Chrome/Edge and cloud sync qualification remain separate work.", 13, muted: true)));
    }

    static (bool Installed, string ExtensionPath) ResolveExtensionLayout()
    {
        string installedExtension = Path.Combine(AppContext.BaseDirectory, "Extension");
        if (Directory.Exists(installedExtension))
            return (true, Path.GetFullPath(installedExtension));

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "extension", "dist");
            if (Directory.Exists(candidate))
                return (false, Path.GetFullPath(candidate));
            dir = dir.Parent;
        }
        return (false, @"extension\dist");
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

        string recoveryDir = Path.GetDirectoryName(Path.GetFullPath(store.ConfigurationPath)) ?? store.DataDirectory;
        var prevSummary = editor.InspectPrevious();
        var recoveryPanel = new StackPanel();
        recoveryPanel.Children.Add(Ui.Text(recoveryDir, 12, muted: true));
        recoveryPanel.Children.Add(Ui.Text("Preserve this directory while investigating settings failures. Retain operations-v1 and append-operations to prevent duplicate writes. Recovery records contain IDs and keyed fingerprints, not passages or URLs. New delivery stops at 50,000 live operations. Do not delete records to bypass the limit; sealed-segment reading is supported while automatic compaction remains staged for a later release.", 13, muted: true));
        string prevStatus = prevSummary.Exists
            ? (prevSummary.Valid
                ? $"Previous snapshot available: revision {prevSummary.Revision}, {prevSummary.DestinationCount} places, {prevSummary.RuleCount} rules."
                : "A .previous snapshot file exists, but it is unreadable or invalid.")
            : "No .previous snapshot exists yet.";
        recoveryPanel.Children.Add(Ui.Text(prevStatus, 13, muted: true));
        var recoveryFeedback = Ui.Feedback(recoveryPanel);
        recoveryFeedback.Tag = "recovery:feedback";
        var restorePrev = Ui.Action("Restore _previous settings", () =>
        {
            if (editor.LoadError is null &&
                !Confirm("Restore the .previous settings snapshot? Your current configuration.json will move to .previous.", "Restore previous settings", MessageBoxImage.Question))
                return;
            long started = Stopwatch.GetTimestamp();
            try
            {
                string? archived = editor.RestorePrevious();
                settingsEpoch++;
                editingRuleId = null;
                LoadDestinationChecks();
                DiagnosticLog.Record(store.DataDirectory, "app", "settings.previous-restored", durationMs: ElapsedMs(started));
                Notify(archived is not null ? $"Previous settings restored · Archived unreadable file ({archived})" : "Previous settings restored");
                Render();
            }
            catch (Exception ex)
            {
                string detail = ex is BeamKeepException bk ? bk.Code : ErrorCodes.InvalidConfiguration;
                DiagnosticLog.Record(store.DataDirectory, "app", "settings.previous-restore-failed", durationMs: ElapsedMs(started), detailCode: detail);
                Ui.Error(recoveryFeedback, "Previous settings could not be restored. Your files on disk were preserved.");
                Notify("Previous settings could not be restored", true, announce: false);
            }
        });
        restorePrev.IsEnabled = prevSummary.Valid;
        restorePrev.Tag = "recovery:restorePrevious";

        var quarantineBtn = Ui.Action("Archive unreadable settings & _reset", () =>
        {
            if (!Confirm("Move unreadable configuration.json to a .corrupt backup file in this folder and start fresh?", "Archive unreadable settings", MessageBoxImage.Warning))
                return;
            long started = Stopwatch.GetTimestamp();
            try
            {
                string? archived = editor.QuarantineUnreadableAndReset();
                settingsEpoch++;
                editingRuleId = null;
                LoadDestinationChecks();
                DiagnosticLog.Record(store.DataDirectory, "app", "settings.corrupt-archived", durationMs: ElapsedMs(started));
                Notify(archived is not null ? $"Archived unreadable settings ({archived}) · Ready for setup" : "Settings reset · Ready for setup");
                Render();
            }
            catch (Exception ex)
            {
                string detail = ex is BeamKeepException bk ? bk.Code : ErrorCodes.InvalidConfiguration;
                DiagnosticLog.Record(store.DataDirectory, "app", "settings.corrupt-archive-failed", durationMs: ElapsedMs(started), detailCode: detail);
                Ui.Error(recoveryFeedback, "Unreadable settings could not be archived. Existing files are preserved.");
                Notify("Unreadable settings could not be archived", true, announce: false);
            }
        }, danger: true);
        quarantineBtn.IsEnabled = editor.LoadError is not null;
        quarantineBtn.Tag = "recovery:quarantine";

        var copyDiagBtn = Ui.Action("Copy _diagnostic summary", () =>
        {
            string summaryText = DiagnosticLog.BuildSanitizedSummary(store.DataDirectory, editor.LoadError is null ? Config : null, editor.LoadError, lastBrowserReport);
            TrySetClipboardText(summaryText, "Privacy-safe diagnostic summary copied", recoveryFeedback);
        });
        copyDiagBtn.Tag = "recovery:copyDiagnostics";

        recoveryPanel.Children.Add(Ui.Actions(restorePrev, quarantineBtn, copyDiagBtn));
        var recoveryExpander = Ui.Disclosure("Recovery files", recoveryPanel);
        if (editor.LoadError is not null) recoveryExpander.IsExpanded = true;
        content.Children.Add(recoveryExpander);
    }
}
