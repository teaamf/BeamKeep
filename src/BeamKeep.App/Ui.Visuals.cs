using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using BeamKeep.Windows;
using Path = System.Windows.Shapes.Path;

namespace BeamKeep.App;

internal enum Symbol { Home, Selection, Folder, Note, Sources, Globe, Link, Check, Question, Warning, Reload, Undo, Add, Edit, Remove, Up, Down, Arrow, Help, Star }

internal static partial class Ui
{
    // Vector strokes follow the foreground, including Windows high contrast.
    // Names belong to the containing control; decorative paths have no tab stop.
    public static FrameworkElement Icon(Symbol symbol, double size = 24, Brush? ink = null)
    {
        string geometry = symbol switch
        {
            Symbol.Home => "M3,11 L12,3 21,11 M5,10 L5,21 10,21 10,15 14,15 14,21 19,21 19,10",
            Symbol.Selection => "M3,4 L8,4 M16,4 L21,4 21,9 M21,16 L21,21 16,21 M8,21 L3,21 3,16 M3,9 L3,4 M7,9 L17,9 M7,13 L17,13 M7,17 L13,17",
            Symbol.Folder => "M2,6 L9,6 11,9 22,9 22,20 2,20 Z M2,9 L2,4 9,4 11,6 21,6 21,9",
            Symbol.Note => "M5,2 L14,2 20,8 20,22 5,22 Z M14,2 L14,8 20,8 M8,12 L16,12 M8,16 L16,16",
            Symbol.Sources => "M2,4 L13,4 17,8 17,19 2,19 Z M6,2 L17,2 21,6 21,17 M5,10 L13,10 M5,14 L13,14",
            Symbol.Globe => "M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 M2,12 L22,12 M12,2 C5,6 5,18 12,22 C19,18 19,6 12,2",
            Symbol.Link => "M9,14 L15,8 M8,16 L6,18 C2,22 -1,17 3,13 L7,9 C10,6 14,9 12,11 M16,8 L18,6 C22,2 25,7 21,11 L17,15 C14,18 10,15 12,13",
            Symbol.Check => "M4,12 L9,17 20,6",
            Symbol.Question => "M8,7 C8,1 19,1 17,8 C16,11 12,10 12,15 M12,19 L12,21",
            Symbol.Warning => "M12,2 L23,21 1,21 Z M12,8 L12,14 M12,17 L12,18",
            Symbol.Reload => "M20,9 A9,9 0 1 0 20,17 M20,3 L20,9 14,9",
            Symbol.Undo => "M9,4 L3,10 9,16 M3,10 L14,10 C22,10 22,21 15,21",
            Symbol.Add => "M12,4 L12,20 M4,12 L20,12",
            Symbol.Edit => "M3,16 L16,3 21,8 8,21 3,21 Z M13,6 L18,11",
            Symbol.Remove => "M4,6 L20,6 M9,6 L9,3 15,3 15,6 M6,6 L7,22 17,22 18,6 M10,10 L10,18 M14,10 L14,18",
            Symbol.Up => "M5,15 L12,8 19,15",
            Symbol.Down => "M5,9 L12,16 19,9",
            Symbol.Arrow => "M3,12 L21,12 M15,6 L21,12 15,18",
            Symbol.Star => "M12,2 L15,8 22,9 17,14 18,21 12,18 6,21 7,14 2,9 9,8 Z",
            _ => "M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 M8,7 C8,3 17,3 16,8 C15,10 12,10 12,14 M12,18 L12,19"
        };
        return new Viewbox { Width = size, Height = size, Child = new Canvas { Width = 24, Height = 24, Children = {
            new Path { Data = Geometry.Parse(geometry), Stroke = ink ?? Ink, StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }
        } } };
    }

    public static Button IconAction(Symbol symbol, string name, Action action, string? label = null, bool primary = false, bool danger = false)
    {
        var button = Action(name, action, primary, danger);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Icon(symbol, 20, button.Foreground));
        if (label is not null) row.Children.Add(new AccessText { Text = label, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        button.Content = row; button.ToolTip = name; button.MinWidth = label is null ? 44 : 100;
        if (label is not null)
        {
            string visibleName = label.Replace("_", "");
            AutomationProperties.SetName(button, name.StartsWith(visibleName, StringComparison.OrdinalIgnoreCase) ? name : visibleName + " · " + name);
        }
        button.Padding = new Thickness(12, 10, 12, 10);
        return button;
    }

    public static Expander Disclosure(string title, params UIElement[] elements)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        foreach (var element in elements) panel.Children.Add(element);
        var disclosure = new Expander { Header = title, Content = panel, Margin = new Thickness(0, 10, 0, 12) };
        AutomationProperties.SetName(disclosure, title); return disclosure;
    }

    public static FrameworkElement Flow(params (Symbol Icon, string Label)[] stages)
    {
        var grid = new Grid { Margin = new Thickness(0, 12, 0, 20) };
        for (int i = 0; i < stages.Length; i++)
        {
            if (i > 0)
            {
                grid.ColumnDefinitions.Add(new() { Width = new GridLength(28) });
                var arrow = Icon(Symbol.Arrow, 22, Muted); Grid.SetColumn(arrow, i * 2 - 1); grid.Children.Add(arrow);
            }
            grid.ColumnDefinitions.Add(new());
            var node = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            node.Children.Add(new Border { Child = Icon(stages[i].Icon, 44, Accent), Background = Surface, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(20), HorizontalAlignment = HorizontalAlignment.Center });
            var caption = Text(stages[i].Label, 14, true); caption.Margin = new Thickness(0, 12, 0, 0); caption.TextAlignment = TextAlignment.Center;
            node.Children.Add(caption); Grid.SetColumn(node, i * 2); grid.Children.Add(node);
        }
        return grid;
    }

    public static FrameworkElement Route(string source, string destination)
    {
        var grid = new Grid(); grid.ColumnDefinitions.Add(new()); grid.ColumnDefinitions.Add(new() { Width = new GridLength(38) }); grid.ColumnDefinitions.Add(new());
        static StackPanel Node(Symbol symbol, string name)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Icon(symbol, 22));
            row.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 230, ToolTip = name }); return row;
        }
        var left = Node(Symbol.Globe, source); var right = Node(Symbol.Folder, destination); var arrow = Icon(Symbol.Arrow, 22, Muted);
        grid.Children.Add(left); Grid.SetColumn(arrow, 1); grid.Children.Add(arrow); Grid.SetColumn(right, 2); grid.Children.Add(right); return grid;
    }

    public static FrameworkElement ModeChoices(string selected, Action<string> changed)
    {
        var grid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Input.KeyboardNavigation.SetTabNavigation(grid, System.Windows.Input.KeyboardNavigationMode.Once);
        System.Windows.Input.KeyboardNavigation.SetDirectionalNavigation(grid, System.Windows.Input.KeyboardNavigationMode.Cycle);
        foreach (var (mode, label, symbol) in new[] { (WriteModes.Create, "New note", Symbol.Note), (WriteModes.ExistingNote, "One note", Symbol.Note), (WriteModes.GroupBySource, "By page", Symbol.Sources) })
        {
            var body = new StackPanel();
            var picture = new Grid { Height = 64, Margin = new Thickness(0, 0, 0, 8) };
            var paper = Icon(symbol, 40); paper.HorizontalAlignment = HorizontalAlignment.Center; picture.Children.Add(paper);
            var modifier = Icon(mode == WriteModes.Create ? Symbol.Add : mode == WriteModes.ExistingNote ? Symbol.Down : Symbol.Globe, 20, Accent);
            modifier.Margin = new Thickness(48, 28, 0, 0); modifier.HorizontalAlignment = HorizontalAlignment.Center; picture.Children.Add(modifier);
            body.Children.Add(picture); var caption = Text(label, 14, true); caption.TextAlignment = TextAlignment.Center; caption.Margin = new Thickness(0); body.Children.Add(caption);
            if (mode != WriteModes.Create) { var experimental = Text("Experimental", 11, muted: true); experimental.TextAlignment = TextAlignment.Center; experimental.Margin = new Thickness(0, 6, 0, 0); body.Children.Add(experimental); }
            var option = new RadioButton { GroupName = "SaveMode", Content = body, IsChecked = mode == selected, ToolTip = WriteModes.Find(mode).Description, BorderBrush = Line, Background = Surface, Foreground = Ink };
            option.SetResourceReference(FrameworkElement.StyleProperty, "ModeTile");
            AutomationProperties.SetName(option, label + " · " + WriteModes.Find(mode).Label); AutomationProperties.SetHelpText(option, WriteModes.Find(mode).Description + " " + WriteModes.Find(mode).Detail);
            option.Checked += (_, _) => changed(mode); grid.Children.Add(option);
        }
        return grid;
    }
}
