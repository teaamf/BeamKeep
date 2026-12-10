using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using BeamKeep.App;
using BeamKeep.Core;
using BeamKeep.Windows;

namespace BeamKeep.E2E.UiaTests;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length >= 2 && args[0] == "--ui-host")
        {
            RunUiHost(args[1], args.Length >= 3 ? args[2] : null, args.Length >= 4 ? args[3] : null);
            return 0;
        }

        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("UIA E2E FAILED: " + name);
            Console.WriteLine("PASS " + name);
            count++;
        }

        var testRoot = Path.Combine(Path.GetTempPath(), "beamkeep-uia-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testRoot);
        try
        {
            RunEmptyFlowTests(testRoot, Check);
            RunConfiguredFlowTests(testRoot, Check);
            RunSettingsWindowAsyncAndClipboardTests(testRoot, Check);
            Console.WriteLine($"{count} UIA E2E behavioral checks passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
        finally
        {
            try
            {
                if (Directory.Exists(@"\\?\" + testRoot))
                    Directory.Delete(@"\\?\" + testRoot, recursive: true);
            }
            catch { }
        }
    }

    private static void RunUiHost(string dataDir, string? chromeManifestPath, string? edgeManifestPath)
    {
        try
        {
            var store = new ConfigurationStore(dataDir);
            Func<Task<BrowserReadinessReport>>? browserProbe = chromeManifestPath is not null
                ? () => BrowserSetupChecker.CheckManifestsAsync(chromeManifestPath, edgeManifestPath)
                : () => BrowserSetupChecker.CheckManifestsAsync(null, null);
            var app = new Application();
            var window = new SettingsWindow(store, browserProbe) { Title = "BeamKeep · UIA E2E" };
            app.Run(window);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("UI HOST EXCEPTION: " + ex);
            throw;
        }
    }

    private static void RunEmptyFlowTests(string testRoot, Action<bool, string> check)
    {
        var dataDir = Path.Combine(testRoot, "empty-state");
        Directory.CreateDirectory(dataDir);
        using var proc = LaunchHost(dataDir, null, null);
        try
        {
            var win = WaitForMainWindow(proc);
            check(WaitForText(win, "Where to?", 5000) is not null, "empty home displays Where to?");

            // First-run Reload must not show an error banner.
            const string emptyReload = "No saved settings yet · Ready for setup";
            check(ReceivesLiveRegionUpdate(win, emptyReload, () => ClickButton(win, "Reload settings")),
                "desktop UI Automation receives the reload status event");
            check(WaitForText(win, emptyReload, 5000) is not null,
                "first-run Reload resets cleanly without error");

            // Visit Quick capture while unconfigured.
            ClickButton(win, "Capture · Quick capture");
            check(WaitForText(win, "Add a place before saving a quick capture.", 5000) is not null,
                "Quick capture guides first-run user to add a place");

            // Visit remaining pages to verify navigation works smoothly on empty store.
            foreach (var nav in new[] { "Places · Destinations", "Rules · Website rules", "Browser setup", "Help and recovery", "Home" })
                ClickButton(win, nav);
            check(WaitForText(win, "From page to note", 3000) is not null, "all 6 pages navigable in empty mode");
        }
        finally
        {
            StopHost(proc);
        }
    }

    private static void RunConfiguredFlowTests(string testRoot, Action<bool, string> check)
    {
        var deepRoot = Path.Combine(testRoot, "configured");
        var dataDir = Path.Combine(deepRoot, "state");
        Directory.CreateDirectory(dataDir);

        // Create >260-char vault path to test long paths end-to-end through WPF SettingsWindow.
        var deepVault = Path.Combine(deepRoot, "vault");
        while (deepVault.Length <= 265) deepVault = Path.Combine(deepVault, "nested-long-vault");
        var newFolder = Path.Combine(deepVault, "NewNotes");
        var existingFolder = Path.Combine(deepVault, "Existing");
        Directory.CreateDirectory(@"\\?\" + newFolder);
        Directory.CreateDirectory(@"\\?\" + existingFolder);
        var existingNote = Path.Combine(existingFolder, "Log.md");
        File.WriteAllText(@"\\?\" + existingNote, "# Existing Log\n");

        var locNew = SafeVault.Authorize("dest-new", deepVault, "NewNotes");
        var locExisting = SafeVault.AuthorizeExisting("dest-existing", deepVault, "Existing", "Log.md");
        var initialConfig = new WindowsConfiguration(
            new(1, 1,
                [
                    new("dest-new", "New Notes", "markdown", WriteModes.Create),
                    new("dest-existing", "Existing Log", "markdown", WriteModes.ExistingNote)
                ],
                [new("r1", "example.com", true, "dest-new", Enabled: true)],
                "dest-new"),
            [locNew, locExisting]);
        var store = new ConfigurationStore(dataDir);
        store.Save(initialConfig);

        // Prepare synthetic native manifest + staged host exe for isolated browser readiness check (zero HKCU writes).
        var dirInfo = new DirectoryInfo(AppContext.BaseDirectory);
        while (dirInfo is not null && !File.Exists(Path.Combine(dirInfo.FullName, "global.json")))
            dirInfo = dirInfo.Parent;
        var repoRoot = dirInfo?.FullName ?? throw new DirectoryNotFoundException("Repository root not found from " + AppContext.BaseDirectory);
        var hostExe = new[]
        {
            Path.Combine(repoRoot, "src", "BeamKeep.Host", "bin", "Debug", "net10.0-windows", "BeamKeep.Host.exe"),
            Path.Combine(repoRoot, "src", "BeamKeep.Host", "bin", "Debug", "net10.0-windows", "win-x64", "BeamKeep.Host.exe")
        }.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("Built BeamKeep.Host.exe not found for UIA browser readiness test.");
        var browserDir = Path.Combine(deepRoot, "browser-readiness");
        var hostStage = Path.Combine(browserDir, "host");
        Directory.CreateDirectory(hostStage);
        foreach (var f in Directory.GetFiles(Path.GetDirectoryName(hostExe)!))
            File.Copy(f, Path.Combine(hostStage, Path.GetFileName(f)), overwrite: true);
        var origin = "chrome-extension://iciolpmonfkjkfafodibpelfhcjfphdg/";
        File.WriteAllText(Path.Combine(hostStage, "allowed-origins.json"), JsonSerializer.Serialize(new[] { origin }));
        string chromeManifest = Path.Combine(browserDir, "com.beamkeep.host.json");
        File.WriteAllText(chromeManifest, JsonSerializer.Serialize(new
        {
            name = "com.beamkeep.host",
            description = "BeamKeep",
            path = Path.Combine(hostStage, "BeamKeep.Host.exe"),
            type = "stdio",
            allowed_origins = new[] { origin }
        }));

        using var proc = LaunchHost(dataDir, chromeManifest, null);
        try
        {
            var win = WaitForMainWindow(proc);

            // 1. Home grammar: "2 places · 1 rule"
            check(WaitForText(win, "2 places · 1 rule", 5000) is not null,
                "Home displays singular grammar '2 places · 1 rule'");

            // 2. Places: ExistingNote Check destination label + persisted destination-checks.json + removable test capture
            ClickButton(win, "Places · Destinations");
            var configBytesBeforeCheck = File.ReadAllBytes(store.ConfigurationPath);
            check(ReceivesLiveRegionUpdate(win, "Existing Log · Note found · No write test", () => ClickButton(win, "Check destination · Existing Log")),
                "desktop UI Automation receives the destination check result event");
            check(WaitForTextContains(win, "Note found · No write test", 8000) is not null,
                "ExistingNote Check destination displays 'Note found · No write test' with Last checked timestamp");
            var checksPath = Path.Combine(dataDir, "destination-checks.json");
            check(File.Exists(checksPath) && File.ReadAllBytes(store.ConfigurationPath).SequenceEqual(configBytesBeforeCheck),
                "Check destination persists destination-checks.json without modifying configuration.json");

            // Removable test capture in >260-char NewNotes vault
            ClickButton(win, "Send test capture · New Notes");
            check(WaitForTextContains(win, "Test note saved", 8000) is not null,
                "Send test capture creates synthetic note in >260-char vault");
            var createdTestFiles = Directory.GetFiles(@"\\?\" + newFolder, "capture-*.md");
            check(createdTestFiles.Length == 1, "Send test capture created exactly one test note on disk");
            ClickButton(win, "Remove test note · New Notes");
            check(WaitForText(win, "Test note removed", 5000) is not null && Directory.GetFiles(@"\\?\" + newFolder, "capture-*.md").Length == 0,
                "Remove test note deletes only the synthetic test note");

            // 3. Rules: Duplicate rule error (blocks Add), overlap warning (non-blocking Add), Undo, Preview reset on URL edit
            ClickButton(win, "Rules · Website rules");
            ClickButton(win, "Add rule · Add a website rule");
            var websiteBox = WaitForControl(win, ControlType.Edit, "Website", 5000);
            var subdomainsCheck = WaitForControl(win, ControlType.CheckBox, "Subdomains", 5000);
            var placeCombo = WaitForControl(win, ControlType.ComboBox, "Place", 5000);
            SelectComboItem(placeCombo!, "New Notes");
            SetCheckBox(subdomainsCheck!, true);
            SetEditText(websiteBox!, "EXAMPLE.COM.");
            check(WaitForText(win, "A rule with this exact website and subdomain setting already exists.", 5000) is not null,
                "duplicate rule predicate shows inline error");
            var addRuleBtn = FindButton(win, "Add");
            check(addRuleBtn is not null && !addRuleBtn.Current.IsEnabled, "Add button is disabled on duplicate rule predicate");

            // Now enter overlapping subdomain rule (non-blocking warning!)
            SetEditText(websiteBox!, "sub.example.com");
            check(WaitForTextContains(win, "Rule 1 (example.com) matches first", 5000) is not null,
                "overlapping subdomain rule shows non-blocking warning naming earlier rule");
            addRuleBtn = FindButton(win, "Add");
            check(addRuleBtn is not null && addRuleBtn.Current.IsEnabled, "Add button stays enabled for non-blocking overlap warning");
            InvokeElement(addRuleBtn!);
            check(WaitForTextContains(win, "sub.example.com", 5000) is not null && store.Load().Routing.Rules.Count == 2,
                "overlapping rule saves cleanly to configuration.json");

            // Undo removes the newly added rule
            ClickButton(win, "Undo last change");
            check(WaitForText(win, "Change undone · Notes kept", 5000) is not null && store.Load().Routing.Rules.Count == 1,
                "Undo restores previous rules cleanly");

            // Routing preview & reset on URL edit
            ExpandSection(win, "Preview a website");
            check(ReceivesLiveRegionUpdate(win, "Rule 1 → New Notes", () => ClickButton(win, "Preview")),
                "desktop UI Automation receives the routing preview result event");
            check(WaitForTextContains(win, "Rule 1 → New Notes", 5000) is not null, "Routing Preview displays matched rule");
            var previewUrlBox = WaitForControl(win, ControlType.Edit, "Page URL", 5000);
            SetEditText(previewUrlBox!, "https://changed.example/");
            Thread.Sleep(250);
            check(FindTextContains(win, "Rule 1 → New Notes") is null, "Routing Preview clears stale result when URL is edited");
            SetEditText(previewUrlBox!, "invalid address");
            check(ReceivesLiveRegionUpdate(win, "Enter a complete HTTP or HTTPS page address to preview routing.",
                () => ClickButton(win, "Preview"), repeat: () => ClickButton(win, "Preview")),
                "desktop UI Automation receives inline validation without repeating unchanged errors");

            // 4. Browser readiness check (injected probe) & context-aware setup disclosure
            ClickButton(win, "Browser setup");
            ClickButton(win, "Check browser setup");
            var chromeReadyEl = WaitForText(win, "Chrome: Ready (handshake verified)", 12000, allowOffscreen: true);
            var edgeNotRegEl = WaitForText(win, "Edge: Not registered", 4000, allowOffscreen: true);
            if (chromeReadyEl is null || edgeNotRegEl is null)
            {
                var texts = win.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
                var seenTexts = string.Join(" | ", texts.Cast<AutomationElement>().Select(t => $"{t.Current.Name}[off={t.Current.IsOffscreen}]"));
                Console.Error.WriteLine("DEBUG Browser page texts: " + seenTexts);
            }
            check(chromeReadyEl is not null && edgeNotRegEl is not null,
                "Browser setup readiness check verifies host handshake and reports Chrome/Edge status");
            ExpandSection(win, "Setup steps · Developer build");
            check(FindButton(win, "Copy extension path") is not null,
                "Browser page shows context-aware Developer setup with Copy extension path");

            // 5. Desktop Quick Capture (no URL -> local desktop provenance in >260-char vault)
            ClickButton(win, "Capture · Quick capture");
            var passageBox = WaitForControl(win, ControlType.Edit, "Passage", 5000);
            var titleBox = WaitForControl(win, ControlType.Edit, "Title (optional)", 5000);
            SetEditText(passageBox!, "UIA Quick Capture Body");
            SetEditText(titleBox!, "UIA Desktop Note");
            check(ReceivesLiveRegionUpdate(win, "Saved locally to New Notes", () => ClickButton(win, "Save note")),
                "desktop UI Automation receives the confirmed local save event");
            check(WaitForTextContains(win, "Saved locally to New Notes", 8000) is not null,
                "Quick capture saves note locally without URL");
            var qcFiles = Directory.GetFiles(@"\\?\" + newFolder, "capture-*.md");
            var qcContent = qcFiles.Length == 1 ? File.ReadAllText(qcFiles[0]) : "";
            check(qcFiles.Length == 1 && qcContent.Contains("> UIA Quick Capture Body") &&
                qcContent.Contains("Source: UIA Desktop Note (Desktop quick capture)") &&
                !qcContent.Contains("https://"),
                "Quick capture writes escaped passage and clean local desktop provenance to >260-char vault");

            // 6. Help page Stage-1 compaction wording & recovery directory
            ClickButton(win, "Help and recovery");
            ExpandSection(win, "Recovery files");
            check(WaitForTextContains(win, "sealed-segment reading is supported", 5000) is not null &&
                WaitForText(win, dataDir, 3000, allowOffscreen: true) is not null &&
                FindButton(win, "Copy diagnostic summary") is not null,
                "Help page displays updated Stage-1 compaction wording, directory path, and diagnostic summary control");

            // 7. D40 live settings-corruption recovery: corrupt disk file while open, attempt mutation, verify no crash & disk untouched
            ClickButton(win, "Places · Destinations");
            var savedBeforeCorrupt = File.ReadAllBytes(store.ConfigurationPath);
            File.WriteAllText(store.ConfigurationPath, "{invalid json");
            ClickButton(win, "Use as default · Existing Log");
            check(!proc.HasExited &&
                WaitForTextContains(win, "Saved settings changed and can no longer be read", 5000) is not null &&
                File.ReadAllText(store.ConfigurationPath) == "{invalid json",
                "D40 corruption recovery refuses commit without crashing or overwriting corrupt file");
            File.WriteAllBytes(store.ConfigurationPath, savedBeforeCorrupt);
            ClickButton(win, "Reload settings");
            check(WaitForText(win, "Settings reloaded", 5000) is not null, "Reload recovers cleanly after settings file is restored");

            // 8. Focus preservation across Render() when toggling a rule
            ClickButton(win, "Rules · Website rules");
            var toggleRule = WaitForControl(win, ControlType.CheckBox, "Enable rule for example.com", 5000);
            if (toggleRule is not null && toggleRule.Current.IsEnabled)
            {
                toggleRule.SetFocus();
                Thread.Sleep(150);
                bool hadFocusBefore = toggleRule.Current.HasKeyboardFocus;
                ((TogglePattern)toggleRule.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
                Thread.Sleep(400);
                var refetched = WaitForControl(win, ControlType.CheckBox, "Enable rule for example.com", 5000);
                var focused = AutomationElement.FocusedElement;
                bool preserved = refetched is not null && (refetched.Current.HasKeyboardFocus ||
                    (focused is not null && focused.Current.ProcessId == proc.Id && focused.Current.Name == "Enable rule for example.com"));
                if (!preserved)
                {
                    Console.WriteLine($"INFO focus diag: hadFocusBefore={hadFocusBefore}, refetched={refetched is not null}, postHasFocus={refetched?.Current.HasKeyboardFocus}, focusedPid={focused?.Current.ProcessId}, hostPid={proc.Id}, focusedName='{focused?.Current.Name}'");
                }
                check(preserved,
                    "SettingsWindow preserves keyboard focus across Render() when toggling a rule");
            }
            else
            {
                check(false, "SettingsWindow preserves keyboard focus across Render() when toggling a rule");
            }
        }
        finally
        {
            StopHost(proc);
        }

        // 9. Corrupt startup banner + user-confirmed Restore previous settings in fresh host process
        var corruptDataDir = Path.Combine(deepRoot, "corrupt-startup-state");
        var corruptStore = new ConfigurationStore(corruptDataDir);
        var validV1 = new WindowsConfiguration(
            new(1, 1, [new("d1", "Valid Place", "markdown", WriteModes.Create)], [], "d1"),
            [new DestinationLocation("d1", Path.GetPathRoot(deepRoot)!, "Vault", "r", "f")]);
        var validV2 = validV1 with { Routing = validV1.Routing with { Revision = 2 } };
        corruptStore.Save(validV1);
        corruptStore.Save(validV2, expectedRevision: 1);
        File.WriteAllText(@"\\?\" + corruptStore.ConfigurationPath, "{broken json");
        using var corruptProc = LaunchHost(corruptDataDir, null, null);
        try
        {
            var win = WaitForMainWindow(corruptProc);
            check(WaitForTextContains(win, "Saved settings could not be read", 5000) is not null,
                "Home displays corrupt-settings recovery banner instead of Where to?");
            ClickButton(win, "Capture · Quick capture");
            check(WaitForTextContains(win, "Saved settings could not be read", 5000) is not null,
                "Quick capture displays corrupt-settings recovery banner when settings are unreadable");
            ClickButton(win, "Places · Destinations");
            check(WaitForText(win, "Places", 5000) is not null &&
                WaitForTextContains(win, "Saved settings could not be read", 5000) is not null,
                "Places displays corrupt-settings recovery banner when settings are unreadable");
            ClickButton(win, "Rules · Website rules");
            check(WaitForText(win, "Website → Place", 5000) is not null &&
                WaitForTextContains(win, "Saved settings could not be read", 5000) is not null,
                "Rules displays corrupt-settings recovery banner when settings are unreadable");
            ClickButton(win, "Open Help and recovery");
            ClickButton(win, "Restore previous settings");
            check(WaitForTextContains(win, "Previous settings restored", 5000) is not null &&
                corruptStore.Load().Routing.Destinations.Count == 1 &&
                Directory.GetFiles(@"\\?\" + corruptDataDir, "configuration.json.corrupt-*").Length == 1,
                "Help page Restore previous settings restores .previous and archives corrupt configuration");
        }
        finally
        {
            StopHost(corruptProc);
        }
    }

    private static void RunSettingsWindowAsyncAndClipboardTests(string testRoot, Action<bool, string> check)
    {
        if (Application.Current is null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var previousSyncContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        try
        {

        static void PumpUntil(Func<bool> condition, int timeoutMs = 5000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (!condition())
            {
                if (DateTime.UtcNow >= deadline)
                    throw new TimeoutException("Timed out waiting for STA Dispatcher condition.");
                var frame = new DispatcherFrame();
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
                Dispatcher.PushFrame(frame);
            }
        }

        static Button GetButton(SettingsWindow win, string tag) =>
            win.FindByTag(tag) as Button ?? throw new InvalidOperationException($"Button '{tag}' not found.");

        static TextBlock GetText(SettingsWindow win, string tag) =>
            win.FindByTag(tag) as TextBlock ?? throw new InvalidOperationException($"TextBlock '{tag}' not found.");

        static TextBox GetTextBox(SettingsWindow win, string tag) =>
            win.FindByTag(tag) as TextBox ?? throw new InvalidOperationException($"TextBox '{tag}' not found.");

        static void ClickTag(SettingsWindow win, string tag)
        {
            var btn = GetButton(win, tag);
            if (!btn.IsEnabled)
                throw new InvalidOperationException($"Button '{tag}' is disabled.");
            btn.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }

        var staRoot = Path.Combine(testRoot, "sta-async");
        var dataDir = Path.Combine(staRoot, "state");
        var vaultDir = Path.Combine(staRoot, "vault");
        var alphaDir = Path.Combine(vaultDir, "Alpha");
        var betaDir = Path.Combine(vaultDir, "Beta");
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(alphaDir);
        Directory.CreateDirectory(betaDir);

        var locA = SafeVault.Authorize("dest-a", vaultDir, "Alpha");
        var locB = SafeVault.Authorize("dest-b", vaultDir, "Beta");
        var config = new WindowsConfiguration(
            new(1, 1,
                [
                    new("dest-a", "Alpha Vault", "markdown", WriteModes.Create),
                    new("dest-b", "Beta Vault", "markdown", WriteModes.Create)
                ],
                [],
                "dest-a"),
            [locA, locB]);
        var store = new ConfigurationStore(dataDir);
        store.Save(config);

        // (a) Round-trip navigation mid-Check browser setup
        {
            var browserTcs = new TaskCompletionSource<BrowserReadinessReport>(TaskCreationOptions.RunContinuationsAsynchronously);
            var win = new SettingsWindow(store, () => browserTcs.Task);
            ClickTag(win, "nav:Browser");
            ClickTag(win, "browser:check");
            check(win.IsBrowserCheckInFlight &&
                  !GetButton(win, "browser:check").IsEnabled &&
                  GetText(win, "browser:feedback").Text == "Checking browser setup…",
                "STA P-A3 (a) Check browser setup disables button and shows progress");

            ClickTag(win, "nav:Overview");
            ClickTag(win, "nav:Browser");
            check(win.IsBrowserCheckInFlight &&
                  !GetButton(win, "browser:check").IsEnabled &&
                  GetText(win, "browser:feedback").Text == "Checking browser setup…",
                "STA P-A3 (a) round-trip navigation preserves disabled Check browser setup state");

            var readyReport = new BrowserReadinessReport(
                new("Chrome", true, "Ready (handshake verified)"),
                new("Edge", false, "Not registered"),
                "Chrome is ready; Edge is not registered.");
            browserTcs.SetResult(readyReport);
            PumpUntil(() => !win.IsBrowserCheckInFlight);
            check(GetButton(win, "browser:check").IsEnabled &&
                  GetText(win, "browser:feedback").Text == readyReport.Summary,
                "STA P-A3 (a) Check browser setup restores button and renders summary after completion");
        }

        // (b) Same-page Render() (Set default) mid-Send test capture, plus util:reload & cross-page I8 mid-Save note
        {
            var testTcs = new TaskCompletionSource<(LocalWriteResult Result, string? CreatedFileName)>(TaskCreationOptions.RunContinuationsAsynchronously);
            int deliverTestCount = 0;
            Guid capturedTestOpId = Guid.Empty;
            var qcTcs = new TaskCompletionSource<QuickCaptureOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
            int deliverQcCount = 0;

            var win = new SettingsWindow(store, () => Task.FromResult(new BrowserReadinessReport(
                new("Chrome", false, "Not registered"), new("Edge", false, "Not registered"), "Not registered")))
            {
                DeliverTestCaptureAsync = (_, _, _, opId) =>
                {
                    deliverTestCount++;
                    capturedTestOpId = opId;
                    return testTcs.Task;
                },
                DeliverQuickCaptureAsync = _ =>
                {
                    deliverQcCount++;
                    return qcTcs.Task;
                }
            };

            ClickTag(win, "nav:Destinations");
            int epochBeforeSetDefault = win.SettingsEpoch;
            ClickTag(win, "dest:sendTest:dest-a");
            check(deliverTestCount == 1 &&
                  capturedTestOpId != Guid.Empty &&
                  win.IsSendingTestCapture("dest-a") &&
                  !GetButton(win, "dest:sendTest:dest-a").IsEnabled,
                "STA P-A3 (b1) Send test capture disables button and passes non-empty operationId");

            ClickTag(win, "dest:default:dest-b");
            check(win.SettingsEpoch == epochBeforeSetDefault &&
                  !GetButton(win, "dest:sendTest:dest-a").IsEnabled &&
                  GetText(win, "dest:testResult:dest-a").Text == "Writing test note…" &&
                  deliverTestCount == 1,
                "STA P-A3 (b1) Set default re-renders without clearing epoch or re-enabling Send test capture");

            testTcs.SetResult((new(ProtocolStatus.Confirmed, null), "capture-test.md"));
            PumpUntil(() => !win.IsSendingTestCapture("dest-a"));
            check(GetButton(win, "dest:sendTest:dest-a").IsEnabled &&
                  GetText(win, "dest:testResult:dest-a").Text.Contains("Test note saved (capture-test.md)", StringComparison.Ordinal) &&
                  win.FindByTag("dest:removeTest:dest-a") is Button,
                "STA P-A3 (b1) Send test capture completes cleanly after same-page Render()");

            testTcs = new TaskCompletionSource<(LocalWriteResult Result, string? CreatedFileName)>(TaskCreationOptions.RunContinuationsAsynchronously);
            ClickTag(win, "dest:sendTest:dest-a");
            check(deliverTestCount == 2 &&
                  win.IsSendingTestCapture("dest-a") &&
                  !GetButton(win, "dest:sendTest:dest-a").IsEnabled &&
                  !GetButton(win, "dest:removeTest:dest-a").IsEnabled,
                "STA P-A3 (b1) second Send test capture disables Remove test note while in flight");

            ClickTag(win, "dest:default:dest-a");
            check(!GetButton(win, "dest:sendTest:dest-a").IsEnabled &&
                  !GetButton(win, "dest:removeTest:dest-a").IsEnabled,
                "STA P-A3 (b1) same-page Render() keeps Remove test note disabled while second Send test capture is in flight");

            testTcs.SetResult((new(ProtocolStatus.Confirmed, null), "capture-test-2.md"));
            PumpUntil(() => !win.IsSendingTestCapture("dest-a"));
            check(GetButton(win, "dest:sendTest:dest-a").IsEnabled &&
                  GetButton(win, "dest:removeTest:dest-a").IsEnabled,
                "STA P-A3 (b1) second Send test capture re-enables both buttons on completion");

            ClickTag(win, "nav:QuickCapture");
            var passage = GetTextBox(win, "qc:passage");
            passage.Text = "Draft passage in flight";
            ClickTag(win, "qc:save");
            check(deliverQcCount == 1 &&
                  win.IsQuickCaptureInFlight &&
                  !GetButton(win, "qc:save").IsEnabled &&
                  !GetButton(win, "qc:paste").IsEnabled &&
                  !GetButton(win, "qc:clear").IsEnabled &&
                  !GetTextBox(win, "qc:passage").IsEnabled,
                "STA P-A3 (b2) Save note disables all interactive Quick capture controls while in flight");

            ClickTag(win, "util:reload");
            check(win.IsQuickCaptureInFlight &&
                  !GetButton(win, "qc:save").IsEnabled &&
                  GetText(win, "qc:feedback").Text == "Saving locally…",
                "STA P-A3 (b2) Reload re-render preserves disabled Save note state while in flight");

            ClickTag(win, "nav:Overview");
            qcTcs.SetResult(new(ProtocolStatus.Confirmed, null, "Beta Vault", "capture-qc.md"));
            PumpUntil(() => !win.IsQuickCaptureInFlight);
            check(win.CurrentPage == SettingsPage.Overview &&
                  win.StatusText.Contains("Saved locally to Beta Vault", StringComparison.Ordinal),
                "STA P-A3 (b2) Save note completion off-page updates status without hijacking active page");

            ClickTag(win, "nav:QuickCapture");
            check(GetTextBox(win, "qc:passage").Text == "" &&
                  GetText(win, "qc:feedback").Text.Contains("Saved locally to Beta Vault", StringComparison.Ordinal),
                "STA P-A3 (b2) I8 clears Quick capture drafts unconditionally on Confirmed even when off-page");
        }

        // (c) Remove mid-Check destination prevents destination-checks.json resurrection (including across Undo)
        {
            store.Save(config);
            var checkStore = new DestinationCheckStore(dataDir);
            checkStore.Remove("dest-a");
            checkStore.Remove("dest-b");

            var authTcs = new TaskCompletionSource<DestinationLocation>(TaskCreationOptions.RunContinuationsAsynchronously);
            var win = new SettingsWindow(store, () => Task.FromResult(new BrowserReadinessReport(
                new("Chrome", false, "Not registered"), new("Edge", false, "Not registered"), "Not registered")))
            {
                AuthorizeDestinationAsync = (_, _) => authTcs.Task,
                Confirm = (_, _, _) => true
            };

            ClickTag(win, "nav:Destinations");
            int epochBeforeRemove = win.SettingsEpoch;
            ClickTag(win, "dest:check:dest-a");
            check(win.IsCheckingDestination("dest-a") &&
                  !GetButton(win, "dest:check:dest-a").IsEnabled &&
                  GetText(win, "dest:checkResult:dest-a").Text == "Checking…",
                "STA P-A3 (c) Check destination enters in-flight state");

            ClickTag(win, "dest:remove:dest-a");
            check(win.SettingsEpoch == epochBeforeRemove + 1 &&
                  win.FindByTag("dest:check:dest-a") is null &&
                  !checkStore.Load().ContainsKey("dest-a"),
                "STA P-A3 (c) Remove mid-Check destination removes card and increments settingsEpoch");

            authTcs.SetResult(locA);
            PumpUntil(() => !win.IsCheckingDestination("dest-a"));
            check(!checkStore.Load().ContainsKey("dest-a"),
                "STA P-A3 (c) stale Check destination completion does not resurrect destination-checks.json");

            ClickTag(win, "util:undo");
            check(win.FindByTag("dest:check:dest-a") is Button &&
                  !checkStore.Load().ContainsKey("dest-a") &&
                  GetText(win, "dest:checkResult:dest-a").Visibility == Visibility.Collapsed,
                "STA P-A3 (c) Undo after Remove does not surface fenced stale destination check result");
        }

        // (d) Clipboard.SetText ExternalException is caught, notifies, and logs clipboard.busy
        {
            var win = new SettingsWindow(store, () => Task.FromResult(new BrowserReadinessReport(
                new("Chrome", false, "Not registered"), new("Edge", false, "Not registered"), "Not registered")))
            {
                SetClipboardText = _ => throw new ExternalException("Clipboard busy", unchecked((int)0x800401D0))
            };

            ClickTag(win, "nav:Help");
            ClickTag(win, "recovery:copyDiagnostics");
            var recentDiag = DiagnosticLog.ReadRecent(dataDir, 20);
            check(win.StatusText == "Clipboard is busy in another app. Try again." &&
                  GetText(win, "recovery:feedback").Text == "Clipboard is busy in another app. Try again." &&
                  recentDiag.Any(r => r.EventCode == "clipboard.busy"),
                "STA P-A3 (d) Copy diagnostic summary handles Clipboard.SetText ExternalException and logs clipboard.busy");

            ClickTag(win, "nav:Browser");
            ClickTag(win, "browser:copyExtensionPath");
            check(win.StatusText == "Clipboard is busy in another app. Try again.",
                "STA P-A3 (d) Copy extension path handles Clipboard.SetText ExternalException gracefully");
        }

        // (e) All 4 async handlers catch unexpected exceptions without escaping async void onto the Dispatcher
        {
            var excDataDir = Path.Combine(staRoot, "state-exceptions");
            Directory.CreateDirectory(excDataDir);
            var excStore = new ConfigurationStore(excDataDir);
            excStore.Save(config);

            static void PumpOnce()
            {
                var frame = new DispatcherFrame();
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => frame.Continue = false);
                Dispatcher.PushFrame(frame);
            }

            int unhandledCount = 0;
            var unhandledTypes = new List<string>();
            void OnUnhandled(object _, DispatcherUnhandledExceptionEventArgs args)
            {
                unhandledCount++;
                unhandledTypes.Add($"{args.Exception.GetType().Name}:{args.Exception.Message}");
                args.Handled = true;
            }

            Dispatcher.CurrentDispatcher.UnhandledException += OnUnhandled;
            try
            {
                var win = new SettingsWindow(excStore, () => Task.FromException<BrowserReadinessReport>(new InvalidOperationException("unexpected browser boom")))
                {
                    AuthorizeDestinationAsync = (_, _) => Task.FromException<DestinationLocation>(new InvalidOperationException("unexpected auth boom")),
                    DeliverTestCaptureAsync = (_, _, _, _) => Task.FromException<(LocalWriteResult Result, string? CreatedFileName)>(new InvalidOperationException("unexpected test boom")),
                    DeliverQuickCaptureAsync = _ => Task.FromException<QuickCaptureOutcome>(new InvalidOperationException("unexpected qc boom"))
                };

                // 1) Check browser setup
                ClickTag(win, "nav:Browser");
                ClickTag(win, "browser:check");
                PumpUntil(() => !win.IsBrowserCheckInFlight);
                PumpOnce();
                var diagBrowser = DiagnosticLog.ReadRecent(excDataDir, 20);
                check(unhandledCount == 0 &&
                      !win.IsBrowserCheckInFlight &&
                      GetButton(win, "browser:check").IsEnabled &&
                      GetText(win, "browser:feedback").Text == "Browser setup could not be checked." &&
                      diagBrowser.Any(r => r.EventCode == "browser.check-failed" && r.DetailCode is null),
                    $"STA P-A3 (e1) Check browser setup catches unexpected InvalidOperationException cleanly (unhandled={string.Join(",", unhandledTypes)})");

                // 2) Check destination
                ClickTag(win, "nav:Destinations");
                ClickTag(win, "dest:check:dest-a");
                PumpUntil(() => !win.IsCheckingDestination("dest-a"));
                PumpOnce();
                var diagDest = DiagnosticLog.ReadRecent(excDataDir, 20);
                check(unhandledCount == 0 &&
                      !win.IsCheckingDestination("dest-a") &&
                      GetButton(win, "dest:check:dest-a").IsEnabled &&
                      GetText(win, "dest:checkResult:dest-a").Text.Contains(SettingsMessages.DestinationCheckFailed, StringComparison.Ordinal) &&
                      diagDest.Any(r => r.EventCode == "destination.auth-failed" && r.DetailCode is null),
                    $"STA P-A3 (e2) Check destination catches unexpected InvalidOperationException cleanly (unhandled={string.Join(",", unhandledTypes)})");

                // 3) Send test capture
                ClickTag(win, "dest:sendTest:dest-a");
                PumpUntil(() => !win.IsSendingTestCapture("dest-a"));
                PumpOnce();
                var diagTest = DiagnosticLog.ReadRecent(excDataDir, 20);
                check(unhandledCount == 0 &&
                      !win.IsSendingTestCapture("dest-a") &&
                      GetButton(win, "dest:sendTest:dest-a").IsEnabled &&
                      GetText(win, "dest:testResult:dest-a").Text == "Capture was not saved. Check the destination and try again." &&
                      diagTest.Any(r => r.EventCode == "capture.test-failed" && r.DetailCode is null),
                    $"STA P-A3 (e3) Send test capture catches unexpected InvalidOperationException cleanly (unhandled={string.Join(",", unhandledTypes)})");

                // 4) Save note
                ClickTag(win, "nav:QuickCapture");
                GetTextBox(win, "qc:passage").Text = "Draft preserved on unexpected exception";
                ClickTag(win, "qc:save");
                PumpUntil(() => !win.IsQuickCaptureInFlight);
                PumpOnce();
                var diagQc = DiagnosticLog.ReadRecent(excDataDir, 20);
                check(unhandledCount == 0 &&
                      !win.IsQuickCaptureInFlight &&
                      GetButton(win, "qc:save").IsEnabled &&
                      GetButton(win, "qc:paste").IsEnabled &&
                      GetButton(win, "qc:clear").IsEnabled &&
                      GetTextBox(win, "qc:passage").IsEnabled &&
                      GetTextBox(win, "qc:passage").Text == "Draft preserved on unexpected exception" &&
                      GetText(win, "qc:feedback").Text == "Capture was not saved. Check the destination and try again." &&
                      diagQc.Any(r => r.EventCode == "capture.quick-failed" && r.DetailCode is null),
                    $"STA P-A3 (e4) Save note catches unexpected InvalidOperationException cleanly (unhandled={string.Join(",", unhandledTypes)})");
            }
            finally
            {
                Dispatcher.CurrentDispatcher.UnhandledException -= OnUnhandled;
            }
        }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousSyncContext);
        }
    }

    private static Process LaunchHost(string dataDir, string? chromeManifest, string? edgeManifest)
    {
        var exe = Environment.ProcessPath!;
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false };
        psi.ArgumentList.Add("--ui-host");
        psi.ArgumentList.Add(dataDir);
        if (chromeManifest is not null) psi.ArgumentList.Add(chromeManifest);
        if (edgeManifest is not null) psi.ArgumentList.Add(edgeManifest);
        return Process.Start(psi) ?? throw new InvalidOperationException("Failed to launch UI host.");
    }

    private static void StopHost(Process proc)
    {
        try
        {
            if (!proc.HasExited)
            {
                proc.CloseMainWindow();
                if (!proc.WaitForExit(3000)) proc.Kill();
                proc.WaitForExit(3000);
            }
        }
        catch { }
    }

    private static AutomationElement WaitForMainWindow(Process proc)
    {
        var deadline = DateTime.UtcNow.AddSeconds(35);
        string? lastError = null;
        var pidCond = new PropertyCondition(AutomationElement.ProcessIdProperty, proc.Id);
        while (DateTime.UtcNow < deadline)
        {
            proc.Refresh();
            if (proc.HasExited) throw new Exception($"UI host exited prematurely with code {proc.ExitCode}.");
            try
            {
                var candidates = AutomationElement.RootElement.FindAll(TreeScope.Children, pidCond);
                foreach (AutomationElement candidate in candidates)
                {
                    if (FindButton(candidate, "Home") is not null) return candidate;
                    lastError = $"window '{candidate.Current.Name}' lacks Home button";
                }
                if (candidates.Count == 0 && proc.MainWindowHandle != IntPtr.Zero)
                {
                    var win = AutomationElement.FromHandle(proc.MainWindowHandle);
                    if (win is not null && FindButton(win, "Home") is not null) return win;
                    lastError = win is null ? "window element null" : $"window '{win.Current.Name}' lacks Home button";
                }
                else if (candidates.Count == 0)
                {
                    lastError = "no top-level UIA windows for process";
                }
            }
            catch (Exception ex)
            {
                lastError = ex.GetType().Name + ": " + ex.Message;
            }
            Thread.Sleep(150);
        }
        throw new Exception($"Timed out waiting for SettingsWindow UIA tree (hwnd=0x{proc.MainWindowHandle:x}, title='{proc.MainWindowTitle}', last='{lastError}').");
    }

    private static AutomationElement? FindButton(AutomationElement root, string name) =>
        root.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
            new PropertyCondition(AutomationElement.NameProperty, name)));

    private static void ClickButton(AutomationElement root, string name)
    {
        var deadline = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < deadline)
        {
            var btn = FindButton(root, name);
            if (btn is not null && btn.Current.IsEnabled)
            {
                InvokeElement(btn);
                Thread.Sleep(150);
                return;
            }
            Thread.Sleep(100);
        }
        throw new Exception($"Enabled button '{name}' not found.");
    }

    private static void InvokeElement(AutomationElement element)
    {
        ((InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    }

    private static bool ReceivesLiveRegionUpdate(AutomationElement root, string expected, Action trigger, Action? repeat = null)
    {
        int matches = 0;
        AutomationEventHandler handler = (sender, _) =>
        {
            try
            {
                if (sender is AutomationElement element && element.Current.Name == expected)
                    Interlocked.Increment(ref matches);
            }
            catch (ElementNotAvailableException) { }
        };
        var liveRegionEvent = AutomationElementIdentifiers.LiveRegionChangedEvent;
        Automation.AddAutomationEventHandler(liveRegionEvent, root, TreeScope.Descendants, handler);
        try
        {
            trigger();
            if (!SpinWait.SpinUntil(() => Volatile.Read(ref matches) > 0, TimeSpan.FromSeconds(6))) return false;
            if (repeat is null) return true;
            repeat();
            return !SpinWait.SpinUntil(() => Volatile.Read(ref matches) > 1, TimeSpan.FromMilliseconds(750));
        }
        finally
        {
            Automation.RemoveAutomationEventHandler(liveRegionEvent, root, handler);
        }
    }

    private static AutomationElement? WaitForControl(AutomationElement root, ControlType type, string name, int timeoutMs)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        var cond = new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, type),
            new PropertyCondition(AutomationElement.NameProperty, name));
        while (DateTime.UtcNow < deadline)
        {
            var found = root.FindFirst(TreeScope.Descendants, cond);
            if (found is not null) return found;
            Thread.Sleep(100);
        }
        return null;
    }

    private static AutomationElement? WaitForControlByName(AutomationElement root, string name, int timeoutMs)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        var cond = new PropertyCondition(AutomationElement.NameProperty, name);
        while (DateTime.UtcNow < deadline)
        {
            var found = root.FindFirst(TreeScope.Descendants, cond);
            if (found is not null) return found;
            Thread.Sleep(100);
        }
        return null;
    }

    private static void SetEditText(AutomationElement edit, string text)
    {
        ((ValuePattern)edit.GetCurrentPattern(ValuePattern.Pattern)).SetValue(text);
        Thread.Sleep(150);
    }

    private static void SetCheckBox(AutomationElement checkbox, bool isChecked)
    {
        var toggle = (TogglePattern)checkbox.GetCurrentPattern(TogglePattern.Pattern);
        var target = isChecked ? ToggleState.On : ToggleState.Off;
        if (toggle.Current.ToggleState != target)
        {
            toggle.Toggle();
            Thread.Sleep(150);
        }
    }

    private static void SelectComboItem(AutomationElement combo, string itemName)
    {
        if (combo.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var ec))
            ((ExpandCollapsePattern)ec).Expand();
        Thread.Sleep(150);
        var item = WaitForControl(combo, ControlType.ListItem, itemName, 3000)
            ?? WaitForControlByName(combo, itemName, 2000)
            ?? throw new Exception($"ComboBox item '{itemName}' not found.");
        ((SelectionItemPattern)item.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Thread.Sleep(150);
        if (combo.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var ec2))
        {
            try { ((ExpandCollapsePattern)ec2).Collapse(); } catch { }
        }
    }

    private static void ExpandSection(AutomationElement root, string title)
    {
        var expander = WaitForControlByName(root, title, 5000)
            ?? throw new Exception($"Expander '{title}' not found.");
        if (expander.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var ec))
        {
            var pattern = (ExpandCollapsePattern)ec;
            if (pattern.Current.ExpandCollapseState != ExpandCollapseState.Expanded)
                pattern.Expand();
            Thread.Sleep(200);
            return;
        }
        var toggle = expander.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
        if (toggle is not null && toggle.TryGetCurrentPattern(TogglePattern.Pattern, out var tp))
        {
            if (((TogglePattern)tp).Current.ToggleState != ToggleState.On)
                ((TogglePattern)tp).Toggle();
            Thread.Sleep(200);
        }
    }

    private static AutomationElement? WaitForText(AutomationElement root, string exactText, int timeoutMs, bool allowOffscreen = false)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            var found = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, exactText));
            if (found is not null && (allowOffscreen || !found.Current.IsOffscreen)) return found;
            Thread.Sleep(100);
        }
        return null;
    }

    private static AutomationElement? FindTextContains(AutomationElement root, string substring)
    {
        var all = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
        foreach (AutomationElement el in all)
        {
            try
            {
                if (!el.Current.IsOffscreen && (el.Current.Name ?? "").Contains(substring, StringComparison.Ordinal))
                    return el;
            }
            catch { }
        }
        return null;
    }

    private static AutomationElement? WaitForTextContains(AutomationElement root, string substring, int timeoutMs)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            var found = FindTextContains(root, substring);
            if (found is not null) return found;
            Thread.Sleep(100);
        }
        return null;
    }
}
