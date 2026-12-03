using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BeamKeep.App;
using BeamKeep.Core;
using BeamKeep.Windows;

namespace BeamKeep.UiReview;

// Actual settings UI against a separate synthetic store, never the user's store.
// UI actions exercise the same editor and routing code used by the product.
internal static class Program
{
    sealed record CaptureEntry(
        string File,
        string Page,
        string StoreState,
        string ActionState,
        string WindowSize,
        string PixelSize,
        int Dpi,
        bool HighContrast,
        bool Synthetic);

    static string FindWorkspaceRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "src", "BeamKeep.App", "BeamKeep.App.csproj")))
                return dir.FullName;
        }
        throw new InvalidOperationException("Run the review build from its repository output directory.");
    }

    [STAThread]
    public static void Main(string[] args)
    {
        var workspace = FindWorkspaceRoot();

        int captureIndex = Array.IndexOf(args, "--capture");
        if (captureIndex >= 0)
        {
            if (captureIndex + 1 >= args.Length || string.IsNullOrWhiteSpace(args[captureIndex + 1]))
                throw new ArgumentException("Usage: BeamKeep.UiReview.exe --capture <output-dir>");
            string rawDir = args[captureIndex + 1];
            string captureDir = Path.IsPathRooted(rawDir)
                ? Path.GetFullPath(rawDir)
                : Path.GetFullPath(Path.Combine(workspace, rawDir));
            RunCaptureSuite(captureDir);
            return;
        }

        bool empty = args.Contains("empty");
        var directory = Path.Combine(workspace, "artifacts", "ui-review-2026-10-05", empty ? "empty" : "configured");
        Directory.CreateDirectory(directory);
        var store = new ConfigurationStore(Path.Combine(directory, "state"));
        if (!File.Exists(store.ConfigurationPath))
        {
            if (empty) store.Save(new(new(1, 1, [], [], null), []));
            else SeedConfiguredStore(directory, store);
        }
        var application = new Application();
        var window = new SettingsWindow(store) { Title = "BeamKeep · UI review" };
        if (args.Contains("compact")) { window.Width = 840; window.Height = 620; }
        application.Run(window);
    }

    static void SeedConfiguredStore(string directory, ConfigurationStore store)
    {
        var vault = Path.Combine(directory, "Research vault");
        foreach (var folder in new[] { "Clippings", "Projects", "Sources" })
            Directory.CreateDirectory(Path.Combine(vault, folder));
        File.WriteAllText(Path.Combine(vault, "Projects", "Research log.md"), "# Research log\n\nSynthetic UI review.\n");
        DestinationProfile[] places =
        [
            new("review-clippings", "Clippings", Mode: WriteModes.Create),
            new("review-log", "Research log", Mode: WriteModes.ExistingNote),
            new("review-sources", "By source", Mode: WriteModes.GroupBySource)
        ];
        DestinationLocation[] locations =
        [
            SafeVault.Authorize(places[0].Id, vault, "Clippings"),
            SafeVault.AuthorizeExisting(places[1].Id, vault, "Projects", "Research log.md"),
            SafeVault.Authorize(places[2].Id, vault, "Sources")
        ];
        store.Save(new(new(
            1,
            1,
            places,
            [
                new("review-x", "x.example", true, "review-log"),
                new("review-y", "y.example", false, "review-log"),
                new("review-s", "sources.example", false, "review-sources")
            ],
            "review-clippings"), locations));
    }

    static void RecreateDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
        Directory.CreateDirectory(path);
    }

    static void RunCaptureSuite(string captureDir)
    {
        Directory.CreateDirectory(captureDir);
        string screenshotsDir = Path.Combine(captureDir, "screenshots");
        Directory.CreateDirectory(screenshotsDir);

        string emptyDir = Path.Combine(captureDir, "empty");
        string configuredDir = Path.Combine(captureDir, "configured");
        string corruptDir = Path.Combine(captureDir, "corrupt");
        RecreateDirectory(emptyDir);
        RecreateDirectory(configuredDir);
        RecreateDirectory(corruptDir);

        var emptyStore = new ConfigurationStore(Path.Combine(emptyDir, "state"));
        emptyStore.Save(new(new(1, 1, [], [], null), []));

        var configuredStore = new ConfigurationStore(Path.Combine(configuredDir, "state"));
        SeedConfiguredStore(configuredDir, configuredStore);

        var corruptStore = new ConfigurationStore(Path.Combine(corruptDir, "state"));
        var corruptVault = Path.Combine(corruptDir, "Research vault");
        Directory.CreateDirectory(Path.Combine(corruptVault, "Clippings"));
        DestinationProfile[] corruptPlaces = [new("corrupt-clippings", "Clippings", Mode: WriteModes.Create)];
        DestinationLocation[] corruptLocations = [SafeVault.Authorize(corruptPlaces[0].Id, corruptVault, "Clippings")];
        corruptStore.Save(new(new(1, 1, corruptPlaces, [], "corrupt-clippings"), corruptLocations));
        corruptStore.Save(new(new(1, 2, corruptPlaces, [new("corrupt-r1", "example.com", true, "corrupt-clippings")], "corrupt-clippings"), corruptLocations), expectedRevision: 1);
        File.WriteAllText(corruptStore.ConfigurationPath, "{broken json");

        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var dispatcher = Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));

        Task<BrowserReadinessReport> MockBrowserProbe() => Task.FromResult(
            new BrowserReadinessReport(
                new("Chrome", true, "Ready (handshake verified)"),
                new("Edge", false, "Not registered"),
                "Chrome host ready · Edge not ready."));

        var captures = new List<CaptureEntry>();

        // 1. Empty store captures
        {
            var win = new SettingsWindow(emptyStore, MockBrowserProbe) { Title = "BeamKeep · UI review (empty)", ShowActivated = false };
            win.Show();
            Pump(dispatcher);

            captures.Add(Capture(win, Path.Combine(screenshotsDir, "first-run.png"), "Overview", "empty", "initial"));

            ClickByTag(win, "nav:Destinations");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "save-modes.png"), "Destinations", "empty", "initial"));

            win.Width = 840;
            win.Height = 620;
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "save-modes-compact.png"), "Destinations", "empty", "compact"));

            win.Width = 1040;
            win.Height = 780;
            ClickByTag(win, "nav:QuickCapture");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "capture-empty.png"), "QuickCapture", "empty", "no-places"));

            win.Close();
            Pump(dispatcher);
        }

        // 2. Configured store captures
        {
            var win = new SettingsWindow(configuredStore, MockBrowserProbe) { Title = "BeamKeep · UI review (configured)", ShowActivated = false };
            win.Show();
            Pump(dispatcher);

            captures.Add(Capture(win, Path.Combine(screenshotsDir, "home.png"), "Overview", "configured", "initial"));

            win.Width = 840;
            win.Height = 620;
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "home-compact.png"), "Overview", "configured", "compact"));

            win.Width = 1040;
            win.Height = 780;
            ClickByTag(win, "nav:QuickCapture");
            Pump(dispatcher);
            if (win.FindByTag("qc:passage") is TextBox passageBox)
                passageBox.Text = "Sample research passage for visual review.";
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "capture.png"), "QuickCapture", "configured", "draft-ready"));

            ClickByTag(win, "nav:Destinations");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "places.png"), "Destinations", "configured", "initial"));

            ClickByTag(win, "dest:check:review-clippings");
            PumpUntil(dispatcher, () => !win.IsCheckingDestination("review-clippings"));
            ClickByTag(win, "dest:sendTest:review-clippings");
            PumpUntil(dispatcher, () => !win.IsSendingTestCapture("review-clippings"));
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "places-test-capture.png"), "Destinations", "configured", "checked-and-test-saved"));

            if (win.FindByTag("dest:removeTest:review-clippings") is Button removeTestBtn)
            {
                removeTestBtn.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Pump(dispatcher);
            }

            ClickByTag(win, "nav:Rules");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "rules.png"), "Rules", "configured", "initial"));

            ClickByTag(win, "nav:Browser");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "browser.png"), "Browser", "configured", "initial"));

            ClickByTag(win, "browser:check");
            PumpUntil(dispatcher, () => !win.IsBrowserCheckInFlight);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "browser-checked.png"), "Browser", "configured", "checked"));

            ClickByTag(win, "nav:Help");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "help.png"), "Help", "configured", "initial"));

            var recoveryExpander = FindExpanderByHeader(win, "Recovery files")
                ?? throw new InvalidOperationException("Could not find 'Recovery files' expander.");
            recoveryExpander.IsExpanded = true;
            Pump(dispatcher);
            FindFirstVisualOrLogical<ScrollViewer>(win)?.ScrollToBottom();
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "help-recovery.png"), "Help", "configured", "recovery-expanded"));

            win.Close();
            Pump(dispatcher);
        }

        // 3. Corrupt store captures (P-A2 startup corrupt banners across Home, Capture, Places, Rules)
        {
            var win = new SettingsWindow(corruptStore, MockBrowserProbe) { Title = "BeamKeep · UI review (corrupt)", ShowActivated = false };
            win.Show();
            Pump(dispatcher);

            captures.Add(Capture(win, Path.Combine(screenshotsDir, "corrupt-home.png"), "Overview", "corrupt", "banner"));

            ClickByTag(win, "nav:QuickCapture");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "corrupt-capture.png"), "QuickCapture", "corrupt", "banner"));

            ClickByTag(win, "nav:Destinations");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "corrupt-places.png"), "Destinations", "corrupt", "banner"));

            ClickByTag(win, "nav:Rules");
            Pump(dispatcher);
            captures.Add(Capture(win, Path.Combine(screenshotsDir, "corrupt-rules.png"), "Rules", "corrupt", "banner"));

            win.Close();
            Pump(dispatcher);
        }

        var metadata = new
        {
            generatedAtUtc = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            candidate = "6-page-alpha-ui-2026-12-01",
            dpi = 96,
            highContrast = SystemParameters.HighContrast,
            synthetic = true,
            captures
        };
        var metadataPath = Path.Combine(captureDir, "ui-review-captures.json");
        File.WriteAllText(metadataPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }));
        Console.WriteLine($"PASS captured {captures.Count} synthetic WPF screenshots to {screenshotsDir}");
        application.Shutdown(0);
    }

    static void ClickByTag(SettingsWindow window, string tag)
    {
        if (window.FindByTag(tag) is not Button button)
            throw new InvalidOperationException($"Button with tag '{tag}' was not found.");
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    static Expander? FindExpanderByHeader(DependencyObject root, string header)
    {
        if (root is Expander exp && Equals(exp.Header, header))
            return exp;
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dep && FindExpanderByHeader(dep, header) is { } found)
                return found;
        }
        return null;
    }

    static T? FindFirstVisualOrLogical<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T match) return match;
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dep && FindFirstVisualOrLogical<T>(dep) is { } found)
                return found;
        }
        if (root is Visual)
        {
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                if (FindFirstVisualOrLogical<T>(VisualTreeHelper.GetChild(root, i)) is { } found)
                    return found;
            }
        }
        return null;
    }

    static void Pump(Dispatcher dispatcher, int iterations = 2)
    {
        for (int i = 0; i < iterations; i++)
        {
            var frame = new DispatcherFrame();
            dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new DispatcherOperationCallback(_ =>
            {
                frame.Continue = false;
                return null;
            }), null);
            Dispatcher.PushFrame(frame);
        }
    }

    static void PumpUntil(Dispatcher dispatcher, Func<bool> condition, int timeoutMs = 10000)
    {
        var sw = Stopwatch.StartNew();
        while (!condition())
        {
            if (sw.ElapsedMilliseconds > timeoutMs)
                throw new TimeoutException("Timed out waiting for async UI operation.");
            Pump(dispatcher, 1);
            Thread.Sleep(20);
        }
        Pump(dispatcher, 2);
    }

    static CaptureEntry Capture(SettingsWindow window, string outputPath, string page, string storeState, string actionState)
    {
        window.UpdateLayout();
        Pump(window.Dispatcher);
        var root = (FrameworkElement)window.Content;
        double width = Math.Max(1d, root.ActualWidth);
        double height = Math.Max(1d, root.ActualHeight);
        int pixelWidth = Math.Max(1, (int)Math.Round(width));
        int pixelHeight = Math.Max(1, (int)Math.Round(height));

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(window.Background ?? Brushes.White, null, new Rect(0, 0, width, height));
            dc.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, width, height));
        }
        var rtb = new RenderTargetBitmap(pixelWidth, pixelHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(outputPath))
            encoder.Save(fs);

        return new CaptureEntry(
            Path.GetFileName(outputPath),
            page,
            storeState,
            actionState,
            $"{(int)Math.Round(window.Width)}x{(int)Math.Round(window.Height)}",
            $"{pixelWidth}x{pixelHeight}",
            96,
            SystemParameters.HighContrast,
            true);
    }
}
