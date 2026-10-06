using System.Windows;
using System.Windows.Controls;
using BeamKeep.Core;

namespace BeamKeep.App;

public sealed partial class SettingsWindow
{
    string ruleHostDraft = "";
    string? ruleDestinationDraft;
    bool ruleSubdomainsDraft;
    string testUrlDraft = "https://example.com/article";
    readonly Dictionary<string, RoutingRule> ruleEdits = [];
    bool addingRule;

    void Routing()
    {
        Heading("Website → Place");
        content.Children.Add(Ui.Text("First match wins", 12, muted: true));
        if (Config.Routing.Rules.Count > 0) content.Children.Add(Ui.IconAction(Symbol.Add, "Add a website rule", () => { addingRule = true; Render(); pageScroll.ScrollToBottom(); }, "_Add rule", true));
        var fallback = new StackPanel();
        fallback.Children.Add(Ui.Route("Other sites", Config.Routing.Destinations.FirstOrDefault(d => d.Id == Config.Routing.DefaultDestinationId)?.Label ?? "Choose each time"));
        var clear = Ui.Action("Ask each time", () => { if (Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = null } }, "Default cleared · Choose each time")) Render(); });
        clear.IsEnabled = editor.CanSave && Config.Routing.DefaultDestinationId is not null;
        fallback.Children.Add(Ui.Actions(clear, Ui.IconAction(Symbol.Folder, "Manage destinations", () => Navigate(SettingsPage.Destinations), "Places")));
        for (int index = 0; index < Config.Routing.Rules.Count; index++)
        {
            var rule = Config.Routing.Rules[index]; var position = index;
            var row = new StackPanel();
            row.Children.Add(Ui.Route(rule.Host, Config.Routing.Destinations.Single(d => d.Id == rule.DestinationId).Label));
            var enabled = new CheckBox { Content = rule.Enabled ? "On" : "Paused", IsChecked = rule.Enabled, IsEnabled = editor.CanSave, MinHeight = 44, Margin = new Thickness(8, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = rule.IncludeSubdomains ? "Includes subdomains" : "Exact hostname" };
            System.Windows.Automation.AutomationProperties.SetName(enabled, "Enable rule for " + rule.Host);
            enabled.Click += (_, _) => { if (Commit(c => c with { Routing = c.Routing with { Rules = c.Routing.Rules.Select(r => r.Id == rule.Id ? r with { Enabled = enabled.IsChecked == true } : r).ToArray() } }, enabled.IsChecked == true ? "Rule enabled." : "Rule paused.")) Render(); else enabled.IsChecked = rule.Enabled; };
            var up = Ui.IconAction(Symbol.Up, "Move rule up", () => MoveRule(rule.Id, -1)); up.IsEnabled = editor.CanSave && position > 0;
            var down = Ui.IconAction(Symbol.Down, "Move rule down", () => MoveRule(rule.Id, 1)); down.IsEnabled = editor.CanSave && position < Config.Routing.Rules.Count - 1;
            var edit = Ui.IconAction(Symbol.Edit, "Edit rule", () => { editingRuleId = rule.Id; ruleEdits[rule.Id] = rule; Render(); }); edit.IsEnabled = editor.CanSave;
            var remove = Ui.IconAction(Symbol.Remove, "Remove rule", () =>
            {
                if (MessageBox.Show(this, $"Remove the rule for {rule.Host}?\n\nNotes and destinations will remain. You can undo this settings change in this window.", "Remove website rule", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                if (Commit(c => c with { Routing = c.Routing with { Rules = c.Routing.Rules.Where(r => r.Id != rule.Id).ToArray() } }, "Rule removed · Notes kept")) { editingRuleId = null; Render(); }
            }, danger: true); remove.IsEnabled = editor.CanSave;
            var order = Ui.Text((index + 1).ToString(), 12, muted: true); order.Margin = new Thickness(0, 0, 6, 0); order.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(Ui.Actions(order, enabled, edit, up, down, remove));
            if (editingRuleId == rule.Id) RuleForm(row, ruleEdits.GetValueOrDefault(rule.Id, rule));
            content.Children.Add(Ui.Section(row));
        }
        content.Children.Add(Ui.Section(fallback));
        if (Config.Routing.Destinations.Count == 0) { content.Children.Add(Ui.Text("Choose a place first", muted: true)); content.Children.Add(Ui.IconAction(Symbol.Add, "Add a destination", () => Navigate(SettingsPage.Destinations), "Add a place", true)); }
        else if (Config.Routing.Rules.Count == 0 || addingRule)
        {
            var form = new StackPanel { IsEnabled = editor.CanSave };
            form.Children.Add(Ui.Text("Add rule", 20, true)); RuleForm(form, null); content.Children.Add(Ui.Section(form));
        }
        var preview = new StackPanel();
        var url = Ui.Input(preview, "Page _URL", testUrlDraft); url.ToolTip = "Preview only; no note is saved"; url.TextChanged += (_, _) => testUrlDraft = url.Text;
        var result = Ui.Feedback(preview);
        preview.Children.Add(Ui.Actions(Ui.Action("_Preview", () =>
        {
            var decision = RoutingEngine.Resolve(new(Guid.NewGuid(), "Preview", url.Text.Trim(), null, "Preview", DateTimeOffset.UtcNow), Config.Routing);
            result.Visibility = Visibility.Visible; result.Foreground = Ui.Ink;
            if (decision.Status == RoutingStatus.Resolved)
            {
                string reason = decision.MatchedRuleId is { } id ? "Rule " + (Config.Routing.Rules.ToList().FindIndex(r => r.Id == id) + 1) : "Default";
                result.Text = reason + " → " + decision.Destination!.Label;
            }
            else if (decision.Status == RoutingStatus.NeedsDestination) result.Text = "Choose in browser";
            else Ui.Error(result, "Enter a complete HTTP or HTTPS page address to preview routing.");
        })));
        content.Children.Add(Ui.Disclosure("Preview a website", preview));
    }

    void MoveRule(string id, int direction)
    {
        if (Commit(c =>
        {
            var rules = c.Routing.Rules.ToList(); int index = rules.FindIndex(r => r.Id == id); int target = index + direction;
            if (index < 0 || target < 0 || target >= rules.Count) return c;
            (rules[index], rules[target]) = (rules[target], rules[index]); return c with { Routing = c.Routing with { Rules = rules } };
        }, "Rule order saved")) Render();
    }

    void RuleForm(StackPanel parent, RoutingRule? existing)
    {
        if (existing is not null) parent.Children.Add(Ui.Text("Edit rule", 16, true));
        var host = Ui.Input(parent, "_Website", existing?.Host ?? ruleHostDraft); host.ToolTip = "example.com or https://example.com/article";
        var subdomains = new CheckBox { Content = "Subdomains", IsChecked = existing?.IncludeSubdomains ?? ruleSubdomainsDraft, Margin = new Thickness(0, 2, 0, 12), ToolTip = "Also match journal.example.com and other subdomains" }; parent.Children.Add(subdomains);
        var targetId = existing?.DestinationId ?? ruleDestinationDraft;
        var selected = Config.Routing.Destinations.ToList().FindIndex(d => d.Id == targetId);
        var destinations = Ui.Choice(Config.Routing.Destinations, "Label", selected); Ui.Field(parent, "_Place", destinations);
        var error = Ui.Feedback(parent);
        void Remember()
        {
            if (existing is null) { ruleHostDraft = host.Text; ruleSubdomainsDraft = subdomains.IsChecked == true; ruleDestinationDraft = (destinations.SelectedItem as DestinationProfile)?.Id; }
            else ruleEdits[existing.Id] = existing with { Host = host.Text, IncludeSubdomains = subdomains.IsChecked == true, DestinationId = (destinations.SelectedItem as DestinationProfile)?.Id ?? existing.DestinationId };
        }
        var save = Ui.Action(existing is null ? "_Add" : "_Save", () =>
        {
            if (!RoutingEngine.TryParseRuleHost(host.Text, out var domain) || destinations.SelectedItem is not DestinationProfile destination) { Ui.Error(error, "Enter a valid website domain and choose a destination."); return; }
            var rule = new RoutingRule(existing?.Id ?? Guid.NewGuid().ToString("N"), domain, subdomains.IsChecked == true, destination.Id, existing?.Enabled ?? true);
            if (Commit(c => c with { Routing = c.Routing with { Rules = existing is null ? [.. c.Routing.Rules, rule] : c.Routing.Rules.Select(r => r.Id == existing.Id ? rule with { Enabled = r.Enabled } : r).ToArray() } }, $"{domain} → {destination.Label}", error))
            { if (existing is null) { ruleHostDraft = ""; ruleDestinationDraft = null; ruleSubdomainsDraft = false; addingRule = false; } editingRuleId = null; Render(); }
        }, true);
        void Validate()
        {
            Remember(); bool valid = RoutingEngine.TryParseRuleHost(host.Text, out _);
            save.IsEnabled = editor.CanSave && valid && destinations.SelectedItem is DestinationProfile;
            if (host.Text.Length > 0 && !valid) Ui.Error(error, "Use a hostname or HTTP(S) address, without credentials, wildcards or spaces inside the hostname."); else error.Visibility = Visibility.Collapsed;
        }
        host.TextChanged += (_, _) => Validate(); subdomains.Click += (_, _) => Validate(); destinations.SelectionChanged += (_, _) => Validate(); Validate();
        if (existing is null) parent.Children.Add(Config.Routing.Rules.Count == 0 ? Ui.Actions(save) : Ui.Actions(save, Ui.Action("Cancel", () => { addingRule = false; Render(); })));
        else parent.Children.Add(Ui.Actions(save, Ui.Action("Cancel", () => { editingRuleId = null; ruleEdits.Remove(existing.Id); Render(); })));
    }
}
