using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using BeamKeep.Windows;

namespace BeamKeep.App;

internal enum SettingsPage { Overview, Destinations, Rules, Browser, Help }

public sealed partial class SettingsWindow : Window
{
    readonly ConfigurationStore store;
    readonly ConfigurationEditor editor;
    readonly StackPanel content = new() { Margin = new Thickness(32, 28, 32, 24), MaxWidth = 1080 };
    readonly TextBlock status = Ui.Text("Local settings", 12, muted: true);
    readonly Dictionary<SettingsPage, Button> navigation = [];
    readonly ScrollViewer pageScroll;
    readonly Button undoButton;
    SettingsPage page = SettingsPage.Overview;
    string? editingRuleId;
    WindowsConfiguration Config => editor.Current;

    public SettingsWindow() : this(new ConfigurationStore()) { }

    public SettingsWindow(ConfigurationStore store)
    {
        this.store = store;
        editor = new(store);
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
        var reload = Ui.IconAction(Symbol.Reload, "Reload settings", Reload);
        undoButton = Ui.IconAction(Symbol.Undo, "Undo last change", Undo);
        utilities.Children.Add(Ui.Actions(reload, undoButton));
        utilities.Children.Add(Ui.Text("Local · Alpha", 12, muted: true));
        DockPanel.SetDock(utilities, Dock.Bottom); sidebar.Children.Add(utilities);
        var menu = new StackPanel { Margin = new Thickness(12, 0, 12, 0) }; sidebar.Children.Add(menu);
        foreach (var (id, title, icon, name) in new[] { (SettingsPage.Overview, "Home", Symbol.Home, "Home"), (SettingsPage.Destinations, "Places", Symbol.Folder, "Destinations"), (SettingsPage.Rules, "Rules", Symbol.Globe, "Website rules"), (SettingsPage.Browser, "Browser", Symbol.Link, "Browser setup"), (SettingsPage.Help, "Help", Symbol.Help, "Help and recovery") })
        {
            var button = Ui.IconAction(icon, name, () => Navigate(id), title); button.Margin = new Thickness(0, 0, 0, 8); button.HorizontalContentAlignment = HorizontalAlignment.Left;
            navigation[id] = button; menu.Children.Add(button);
        }
        var body = new DockPanel(); Grid.SetColumn(body, 1); shell.Children.Add(body);
        var footer = new Border { Child = status, Background = Ui.Surface, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(32, 14, 32, 8) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        DockPanel.SetDock(footer, Dock.Bottom); body.Children.Add(footer);
        pageScroll = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        body.Children.Add(pageScroll);
        if (editor.LoadError is not null) Notify("Settings could not be read. Existing files are preserved. See Help and recovery before making changes.", true);
        Render();
    }

    void Navigate(SettingsPage destination)
    {
        bool changed = page != destination;
        page = destination; Render();
        if (changed) pageScroll.ScrollToTop();
    }
    void Render()
    {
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
        switch (page)
        {
            case SettingsPage.Overview: Overview(); break;
            case SettingsPage.Destinations: Destinations(); break;
            case SettingsPage.Rules: Routing(); break;
            case SettingsPage.Browser: Browser(); break;
            case SettingsPage.Help: Help(); break;
        }
    }
    void Heading(string title, string? description = null)
    {
        content.Children.Add(Ui.Text(title, 30, true)); if (description is not null) content.Children.Add(Ui.Text(description, 14, muted: true));
    }
    void Notify(string message, bool problem = false)
    {
        status.Text = message; status.Foreground = problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted;
    }
    void Reload()
    {
        try { editor.Reload(); editingRuleId = null; Notify("Settings reloaded"); Render(); }
        catch { Notify("Saved settings could not be reloaded. Your current view and files are preserved. See Help and recovery.", true); }
    }
    void Undo()
    {
        try { editor.Undo(); editingRuleId = null; Notify("Change undone · Notes kept"); Render(); }
        catch (BeamKeepException ex) when (ex.Code == "CONFIGURATION_CHANGED") { Notify("Another window saved first. Reload settings before changing anything. Nothing was overwritten.", true); }
        catch { Notify("The change could not be undone. Current settings and notes were preserved.", true); }
    }
    bool Commit(Func<WindowsConfiguration, WindowsConfiguration> change, string message, TextBlock? inline = null)
    {
        try { editor.Commit(change); Notify(message); return true; }
        catch (BeamKeepException ex)
        {
            string error = ex.Code switch
            {
                "CONFIGURATION_CHANGED" => "Another settings window saved first. Reload settings, then apply your change again. Nothing was overwritten.",
                "CONFIGURATION_BUSY" => "Another window is saving. Wait briefly, then try again.",
                "CONFIGURATION_TOO_LARGE" => "These settings are too large. Shorten names or reduce rules before trying again.",
                "INVALID_CONFIGURATION" => editor.CanSave ? "Check names and domains. You can have up to 100 destinations and 1,000 rules." : "Saving is disabled until valid settings can be loaded. See Help and recovery.",
                _ => "Settings could not be saved. Check local folder access and available disk space. Your last saved settings remain active."
            };
            if (inline is not null) Ui.Error(inline, error); Notify(error, true); return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
        {
            const string error = "Settings could not be saved. Your last saved settings remain active. Check folder access and available disk space.";
            if (inline is not null) Ui.Error(inline, error); Notify(error, true); return false;
        }
    }
}
