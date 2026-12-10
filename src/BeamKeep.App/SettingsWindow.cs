using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using BeamKeep.Core;
using BeamKeep.Windows;

namespace BeamKeep.App;

internal enum SettingsPage { Overview, QuickCapture, Destinations, Rules, Browser, Help }
// One registry entry per settings page (redesign Phase 5, D17 registry): the sidebar button
// and the page renderer come from the same row, so they cannot drift apart.
internal sealed record SettingsPageEntry(SettingsPage Id, string Title, Symbol Icon, string Name, Action Render);

public sealed partial class SettingsWindow : Window
{
    readonly ConfigurationStore store;
    readonly DestinationCheckStore checkStore;
    readonly ConfigurationEditor editor;
    readonly Func<Task<BrowserReadinessReport>> checkBrowserSetup;
    readonly StackPanel content = new() { Margin = new Thickness(32, 28, 32, 24), MaxWidth = 1080 };
    readonly TextBlock status = Ui.Text("Local settings", 12, muted: true);
    readonly Dictionary<SettingsPage, Button> navigation = [];
    readonly SettingsPageEntry[] pages;
    readonly ScrollViewer pageScroll;
    readonly Button reloadButton;
    readonly Button undoButton;
    SettingsPage page = SettingsPage.Overview;
    string? editingRuleId;
    bool browserCheckInFlight;
    string? browserCheckError;
    readonly HashSet<string> checkingDestinationIds = new(StringComparer.Ordinal);
    readonly HashSet<string> sendingTestDestinationIds = new(StringComparer.Ordinal);
    bool quickCaptureInFlight;
    int settingsEpoch;
    WindowsConfiguration Config => editor.Current;

    internal Func<DestinationProfile, DestinationLocation, Task<DestinationLocation>> AuthorizeDestinationAsync { get; set; }
    internal Func<DestinationProfile, DestinationLocation, int, Guid, Task<(LocalWriteResult Result, string? CreatedFileName)>> DeliverTestCaptureAsync { get; set; }
    internal Func<QuickCaptureRequest, Task<QuickCaptureOutcome>> DeliverQuickCaptureAsync { get; set; }
    internal Action<string> SetClipboardText { get; set; } = Clipboard.SetText;
    internal Func<string, string, MessageBoxImage, bool> Confirm { get; set; }

    internal FrameworkElement? FindByTag(string tag) => FindElementByTag(this, tag);
    internal SettingsPage CurrentPage => page;
    internal int SettingsEpoch => settingsEpoch;
    internal string StatusText => status.Text;
    internal bool IsCheckingDestination(string destinationId) => checkingDestinationIds.Contains(destinationId);
    internal bool IsSendingTestCapture(string destinationId) => sendingTestDestinationIds.Contains(destinationId);
    internal bool IsBrowserCheckInFlight => browserCheckInFlight;
    internal bool IsQuickCaptureInFlight => quickCaptureInFlight;

    public SettingsWindow() : this(new ConfigurationStore()) { }

    public SettingsWindow(ConfigurationStore store) : this(store, null) { }

    internal SettingsWindow(ConfigurationStore store, Func<Task<BrowserReadinessReport>>? checkBrowserSetup)
    {
        this.store = store;
        this.checkStore = new(store.DataDirectory);
        this.checkBrowserSetup = checkBrowserSetup ?? (() => BrowserSetupChecker.CheckCurrentUserAsync());
        AuthorizeDestinationAsync = (destination, location) => Task.Run(() => destination.Mode == WriteModes.ExistingNote
            ? SafeVault.AuthorizeExisting(destination.Id, location.RootPath, location.Folder, location.NoteFileName!)
            : SafeVault.Authorize(destination.Id, location.RootPath, location.Folder));
        DeliverTestCaptureAsync = (destination, location, revision, opId) =>
            Task.Run(() => QuickCaptureService.DeliverTestCapture(this.store, destination, location, revision, opId));
        DeliverQuickCaptureAsync = request => Task.Run(() => QuickCaptureService.Deliver(this.store, request));
        Confirm = (message, caption, icon) =>
            MessageBox.Show(this, message, caption, MessageBoxButton.YesNo, icon, MessageBoxResult.No) == MessageBoxResult.Yes;
        editor = new(store);
        LoadDestinationChecks();
        Title = "BeamKeep"; Width = 1040; Height = 780; MinWidth = 840; MinHeight = 620;
        FontFamily = new FontFamily("Segoe UI"); FontSize = 14; Foreground = Ui.Ink; Background = Ui.Canvas;
        Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(new Uri("/BeamKeep.App;component/Theme.xaml", UriKind.Relative)));
        var shell = new Grid(); shell.ColumnDefinitions.Add(new() { Width = new GridLength(184) }); shell.ColumnDefinitions.Add(new()); Content = shell;
        var sidebar = new DockPanel { Background = Ui.Surface, LastChildFill = true };
        var sidebarBorder = new Border { Child = sidebar, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 1, 0) }; shell.Children.Add(sidebarBorder);
        var brand = new StackPanel { Margin = new Thickness(24, 28, 20, 28) };
        brand.Children.Add(Ui.Icon(Symbol.Selection, 30, Ui.Accent)); brand.Children.Add(Ui.Text("BeamKeep", 23, true));
        DockPanel.SetDock(brand, Dock.Top); sidebar.Children.Add(brand);
        var utilities = new StackPanel { Margin = new Thickness(20, 12, 12, 18) };
        reloadButton = Ui.IconAction(Symbol.Reload, "Reload settings", Reload);
        reloadButton.ToolTip = "Reload settings (F5)";
        reloadButton.Tag = "util:reload";
        undoButton = Ui.IconAction(Symbol.Undo, "Undo last change", Undo);
        undoButton.ToolTip = "Undo last change (Ctrl+Z)";
        undoButton.Tag = "util:undo";
        utilities.Children.Add(Ui.Actions(reloadButton, undoButton));
        utilities.Children.Add(Ui.Text("Local · Alpha", 12, muted: true));
        DockPanel.SetDock(utilities, Dock.Bottom); sidebar.Children.Add(utilities);
        var menu = new StackPanel { Margin = new Thickness(12, 0, 12, 0) }; sidebar.Children.Add(menu);
        pages =
        [
            new(SettingsPage.Overview, "Home", Symbol.Home, "Home", Overview),
            new(SettingsPage.QuickCapture, "Capture", Symbol.Selection, "Quick capture", QuickCapture),
            new(SettingsPage.Destinations, "Places", Symbol.Folder, "Destinations", Destinations),
            new(SettingsPage.Rules, "Rules", Symbol.Globe, "Website rules", Routing),
            new(SettingsPage.Browser, "Browser", Symbol.Link, "Browser setup", Browser),
            new(SettingsPage.Help, "Help", Symbol.Help, "Help and recovery", Help),
        ];
        foreach (var (id, title, icon, name, _) in pages)
        {
            var button = Ui.IconAction(icon, name, () => Navigate(id), title); button.Margin = new Thickness(0, 0, 0, 8); button.HorizontalContentAlignment = HorizontalAlignment.Left;
            button.Tag = $"nav:{id}";
            navigation[id] = button; menu.Children.Add(button);
        }
        var body = new DockPanel(); Grid.SetColumn(body, 1); shell.Children.Add(body);
        var footer = new Border { Child = status, Background = Ui.Surface, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(32, 14, 32, 8) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        DockPanel.SetDock(footer, Dock.Bottom); body.Children.Add(footer);
        pageScroll = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        body.Children.Add(pageScroll);
        PreviewKeyDown += OnWindowPreviewKeyDown;
        if (editor.LoadError is not null) Notify("Settings could not be read. Existing files are preserved. See Help and recovery before making changes.", true);
        Render();
    }

    void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5 && Keyboard.Modifiers == ModifierKeys.None)
        {
            Reload();
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.Z && Keyboard.FocusedElement is not TextBoxBase)
            {
                if (undoButton.IsEnabled) Undo();
                e.Handled = true;
                return;
            }
            int pageIndex = e.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                Key.D4 or Key.NumPad4 => 3,
                Key.D5 or Key.NumPad5 => 4,
                Key.D6 or Key.NumPad6 => 5,
                _ => -1
            };
            if (pageIndex >= 0 && pageIndex < pages.Length)
            {
                Navigate(pages[pageIndex].Id);
                navigation[pages[pageIndex].Id].Focus();
                e.Handled = true;
            }
        }
    }

    void Navigate(SettingsPage destination)
    {
        bool changed = page != destination;
        page = destination; Render();
        if (changed) pageScroll.ScrollToTop();
    }
    void Render()
    {
        string? focusKey = ((Keyboard.FocusedElement ?? FocusManager.GetFocusedElement(this)) as FrameworkElement)?.Tag as string;
        content.Children.Clear();
        // The scroll area is a tab stop; name it after the page so it is not announced as "pane".
        AutomationProperties.SetName(pageScroll, AutomationProperties.GetName(navigation[page]));
        undoButton.IsEnabled = editor.CanSave && editor.UndoCount > 0;
        foreach (var (id, button) in navigation)
        {
            button.Foreground = Ui.Ink;
            button.Background = id == page ? (SystemParameters.HighContrast ? SystemColors.WindowBrush : Ui.Brush("#E4F1ED")) : Ui.Surface;
            button.BorderBrush = id == page ? Ui.Accent : Ui.Surface;
            button.FontWeight = id == page ? FontWeights.SemiBold : FontWeights.Normal;
        }
        Array.Find(pages, entry => entry.Id == page)?.Render();
        if (focusKey is not null) RestoreFocusByTag(focusKey);
    }
    bool RestoreFocusByTag(string focusKey)
    {
        var match = FindElementByTag(content, focusKey)
            ?? navigation.Values.FirstOrDefault(b => Equals(b.Tag, focusKey))
            ?? (Equals(reloadButton.Tag, focusKey) ? reloadButton : Equals(undoButton.Tag, focusKey) ? undoButton : null);
        if (match is not { IsEnabled: true, Focusable: true })
            return false;
        FocusManager.SetFocusedElement(this, match);
        bool focused = match.IsVisible && match.Focus();
        if (!match.IsLoaded)
        {
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
            {
                if (match is { IsEnabled: true, IsVisible: true, Focusable: true })
                {
                    FocusManager.SetFocusedElement(this, match);
                    match.Focus();
                }
            });
        }
        return focused || !match.IsLoaded;
    }
    static FrameworkElement? FindElementByTag(DependencyObject root, string focusKey)
    {
        if (root is FrameworkElement fe && Equals(fe.Tag, focusKey)) return fe;
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dep && FindElementByTag(dep, focusKey) is { } hit)
                return hit;
        }
        return null;
    }
    void AddCorruptSettingsBanner()
    {
        var banner = new StackPanel();
        banner.Children.Add(Ui.Text("Saved settings could not be read", 18, true));
        banner.Children.Add(Ui.Text("Your existing files on disk are preserved, and editing is paused until settings are reloaded, restored, or archived.", 13, muted: true));
        var openRecovery = Ui.IconAction(Symbol.Help, "Open Help and recovery", () => Navigate(SettingsPage.Help), "_Open Help and recovery", true);
        openRecovery.Tag = "recovery:openHelp";
        var reloadNow = Ui.IconAction(Symbol.Reload, "Reload settings", Reload, "_Reload");
        reloadNow.Tag = "recovery:reload";
        banner.Children.Add(Ui.Actions(openRecovery, reloadNow));
        content.Children.Add(Ui.Section(banner));
    }
    void Heading(string title, string? description = null)
    {
        content.Children.Add(Ui.Text(title, 30, true)); if (description is not null) content.Children.Add(Ui.Text(description, 14, muted: true));
    }
    void Notify(string message, bool problem = false, bool announce = true)
    {
        status.Text = message; status.Foreground = problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted;
        if (announce) Ui.Announce(status);
    }
    static int ElapsedMs(long startedTimestamp) =>
        (int)Math.Clamp(Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds, 0d, int.MaxValue);
    bool TrySetClipboardText(string text, string successMessage, TextBlock? inlineFeedback = null)
    {
        const string busyMessage = "Clipboard is busy in another app. Try again.";
        long started = Stopwatch.GetTimestamp();
        try
        {
            SetClipboardText(text);
            if (inlineFeedback is not null && inlineFeedback.Text == busyMessage)
                inlineFeedback.Visibility = Visibility.Collapsed;
            Notify(successMessage);
            return true;
        }
        catch (ExternalException)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "clipboard.busy", durationMs: ElapsedMs(started));
            if (inlineFeedback is not null) Ui.Error(inlineFeedback, busyMessage, announce: false);
            Notify(busyMessage, true);
            return false;
        }
    }
    void Reload()
    {
        long started = Stopwatch.GetTimestamp();
        try
        {
            bool loaded = editor.ReloadOrSetup();
            settingsEpoch++;
            editingRuleId = null;
            LoadDestinationChecks();
            Notify(loaded ? "Settings reloaded" : "No saved settings yet · Ready for setup");
            Render();
        }
        catch (Exception ex)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "settings.reload-failed", durationMs: ElapsedMs(started), detailCode: ex is BeamKeepException bk ? bk.Code : ErrorCodes.InvalidConfiguration);
            Notify("Saved settings could not be reloaded. Your current view and files are preserved. See Help and recovery.", true);
        }
    }
    void Undo()
    {
        long started = Stopwatch.GetTimestamp();
        try { editor.Undo(); settingsEpoch++; editingRuleId = null; Notify("Change undone · Notes kept"); Render(); }
        catch (BeamKeepException ex)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "settings.undo-failed", durationMs: ElapsedMs(started), detailCode: ex.Code);
            Notify(SettingsMessages.UndoRefused(ex.Code), true);
        }
        catch
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "settings.undo-failed", durationMs: ElapsedMs(started));
            Notify(SettingsMessages.UndoRefused(null), true);
        }
    }
    bool Commit(Func<WindowsConfiguration, WindowsConfiguration> change, string message, TextBlock? inline = null)
    {
        long started = Stopwatch.GetTimestamp();
        try { editor.Commit(change); Notify(message); return true; }
        catch (BeamKeepException ex)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "settings.save-failed", durationMs: ElapsedMs(started), detailCode: ex.Code);
            string error = SettingsMessages.SaveRefused(ex.Code, editor.CanSave);
            if (inline is not null) Ui.Error(inline, error, announce: false); Notify(error, true); return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "settings.save-failed", durationMs: ElapsedMs(started));
            const string error = SettingsMessages.SaveFailed;
            if (inline is not null) Ui.Error(inline, error, announce: false); Notify(error, true); return false;
        }
    }
}
