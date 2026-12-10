using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace BeamKeep.App;

internal static partial class Ui
{
    public static Brush Ink => SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brush("#192F3B");
    public static Brush Muted => SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brush("#516471");
    public static Brush Accent => SystemParameters.HighContrast ? SystemColors.HighlightBrush : Brush("#155E54");
    public static Brush Surface => SystemParameters.HighContrast ? SystemColors.WindowBrush : Brushes.White;
    public static Brush Canvas => SystemParameters.HighContrast ? SystemColors.WindowBrush : Brush("#F3F6F7");
    public static Brush Line => SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brush("#D8E1E5");
    public static Brush Brush(string value) => (Brush)new BrushConverter().ConvertFromString(value)!;
    public static TextBlock Text(string text, double size = 14, bool strong = false, bool muted = false) => new()
    {
        Text = text, FontSize = size, FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = muted ? Muted : Ink, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 10), LineHeight = size * 1.5
    };
    public static Border Section(StackPanel body) => new()
    {
        Child = body, Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 18),
        Background = Surface, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9)
    };
    public static Button Action(string label, Action action, bool primary = false, bool danger = false)
    {
        var button = new Button
        {
            Content = label, Padding = new Thickness(16, 10, 16, 10), Margin = new Thickness(0, 2, 10, 2),
            MinHeight = 42, MinWidth = 100, Cursor = System.Windows.Input.Cursors.Hand,
            Background = primary ? Accent : Surface,
            Foreground = primary ? SystemColors.HighlightTextBrush : danger && !SystemParameters.HighContrast ? Brush("#933B35") : Ink,
            BorderBrush = primary ? Accent : Line, BorderThickness = new Thickness(1),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        AutomationProperties.SetName(button, label.Replace("_", ""));
        button.Click += (_, _) => action(); return button;
    }
    public static TextBox Input(StackPanel parent, string label, string value = "", string? hint = null)
    {
        var box = new TextBox { Text = value, Padding = new Thickness(10), MinHeight = 40, Margin = new Thickness(0, 0, 0, 8), MaxLength = 8192 };
        Field(parent, label, box, hint); return box;
    }
    public static void Field(StackPanel parent, string label, Control control, string? hint = null)
    {
        parent.Children.Add(new Label { Content = label, Target = control, Padding = new Thickness(0, 0, 0, 6), FontWeight = FontWeights.SemiBold, Foreground = Ink });
        AutomationProperties.SetName(control, label.Replace("_", "")); parent.Children.Add(control);
        if (hint is not null) parent.Children.Add(Text(hint, 12, muted: true));
    }
    public static ComboBox Choice<T>(IReadOnlyList<T> items, string displayMember, int selected = 0)
    {
        var itemStyle = new Style(typeof(ComboBoxItem));
        itemStyle.Setters.Add(new Setter(AutomationProperties.NameProperty, new Binding(displayMember)));
        return new ComboBox
        {
            ItemsSource = items, DisplayMemberPath = displayMember, SelectedIndex = selected,
            ItemContainerStyle = itemStyle,
            Padding = new Thickness(10), MinHeight = 40, Margin = new Thickness(0, 0, 0, 8)
        };
    }
    public static WrapPanel Actions(params UIElement[] actions)
    {
        var panel = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var action in actions) panel.Children.Add(action); return panel;
    }
    public static TextBlock Feedback(StackPanel parent)
    {
        var text = Text("", 13); text.Visibility = Visibility.Collapsed;
        AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite);
        parent.Children.Add(text); return text;
    }
    public static void Announce(TextBlock target)
    {
        if (target.IsLoaded && target.IsVisible && AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            UIElementAutomationPeer.CreatePeerForElement(target)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    public static void Error(TextBlock target, string message, bool announce = true)
    {
        bool changed = target.Visibility != Visibility.Visible || target.Text != message;
        target.Text = message; target.Visibility = Visibility.Visible;
        target.Foreground = SystemParameters.HighContrast ? Ink : Brush("#933B35");
        if (announce && changed) Announce(target);
    }
}
