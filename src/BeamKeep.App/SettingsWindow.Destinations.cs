using System.IO;
using System.Windows;
using System.Windows.Controls;
using BeamKeep.Core;
using BeamKeep.Windows;
using Microsoft.Win32;

namespace BeamKeep.App;

public sealed partial class SettingsWindow
{
    string destinationNameDraft = "";
    string destinationModeDraft = WriteModes.Create;
    string destinationFilterDraft = "";
    readonly Dictionary<string, (string Message, bool Problem)> destinationChecks = [];
    bool addingDestination;

    void Destinations()
    {
        Heading("Places");
        if (Config.Routing.Destinations.Count > 0)
            content.Children.Add(Ui.IconAction(Symbol.Add, "Add a destination", () => { addingDestination = true; Render(); pageScroll.ScrollToBottom(); }, "_Add a place", true));
        var list = new StackPanel();
        if (Config.Routing.Destinations.Count > 3 || destinationFilterDraft.Length > 0)
        {
            var search = Ui.Input(content, "_Find", destinationFilterDraft);
            search.TextChanged += (_, _) => { destinationFilterDraft = search.Text; RenderDestinationList(list); };
        }
        content.Children.Add(list); RenderDestinationList(list);
        if (Config.Routing.Destinations.Count > 0 && !addingDestination) return;
        var form = new StackPanel { IsEnabled = editor.CanSave };
        form.Children.Add(Ui.Text("Add a place", 20, true));
        var name = Ui.Input(form, "_Name", destinationNameDraft); name.MaxLength = 200;
        name.ToolTip = "A name to recognize in the browser, such as Reading log";
        var detail = Ui.Text(WriteModes.Find(destinationModeDraft).Description + " " + WriteModes.Find(destinationModeDraft).Detail, 13, muted: true);
        var error = Ui.Feedback(form);
        var choose = Ui.Action(destinationModeDraft == WriteModes.ExistingNote ? "Choose _note…" : "Choose _folder…", () =>
        {
            if (AddDestination(name.Text, destinationModeDraft, error))
            { destinationNameDraft = ""; destinationFilterDraft = ""; addingDestination = false; Render(); }
        }, true);
        choose.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
        name.TextChanged += (_, _) => { destinationNameDraft = name.Text; choose.IsEnabled = !string.IsNullOrWhiteSpace(name.Text); error.Visibility = Visibility.Collapsed; };
        var modes = Ui.ModeChoices(destinationModeDraft, mode =>
        {
            var option = WriteModes.Find(mode); destinationModeDraft = mode; detail.Text = option.Description + " " + option.Detail;
            choose.Content = mode == WriteModes.ExistingNote ? "Choose _note…" : "Choose _folder…";
            System.Windows.Automation.AutomationProperties.SetName(choose, mode == WriteModes.ExistingNote ? "Choose note" : "Choose folder");
            error.Visibility = Visibility.Collapsed;
        });
        form.Children.Insert(3, modes);
        var cancel = Ui.Action("Cancel", () => { addingDestination = false; Render(); });
        form.Children.Add(Config.Routing.Destinations.Count == 0 ? Ui.Actions(choose) : Ui.Actions(choose, cancel));
        form.Children.Add(Ui.Disclosure("Details", detail, Ui.Text("Choose the vault first, then its folder or note. Cancelling either picker changes nothing.", 12, muted: true)));
        content.Children.Add(Ui.Section(form));
    }

    void RenderDestinationList(StackPanel list)
    {
        list.Children.Clear();
        var matches = Config.Routing.Destinations.Where(d => d.Label.Contains(destinationFilterDraft.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length == 0 && Config.Routing.Destinations.Count > 0) list.Children.Add(Ui.Text("No matches", muted: true));
        foreach (var destination in matches)
        {
            var location = Config.Locations.Single(x => x.DestinationId == destination.Id);
            var card = new StackPanel(); bool isDefault = destination.Id == Config.Routing.DefaultDestinationId;
            var layout = new Grid(); layout.ColumnDefinitions.Add(new()); layout.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            var info = new StackPanel { Margin = new Thickness(0, 0, 18, 0) }; layout.Children.Add(info);
            var header = new DockPanel();
            var icon = Ui.Icon(destination.Mode == WriteModes.ExistingNote ? Symbol.Note : Symbol.Folder, 26, Ui.Accent); icon.Margin = new Thickness(0, 0, 12, 8); DockPanel.SetDock(icon, Dock.Left); header.Children.Add(icon);
            var title = Ui.Text(destination.Label, 18, true); header.Children.Add(title); info.Children.Add(header);
            var modeName = destination.Mode == WriteModes.Create ? "New note" : destination.Mode == WriteModes.ExistingNote ? "One note · Experimental" : "By page · Experimental";
            info.Children.Add(Ui.Text(modeName, 12, muted: true));
            string path = Path.Combine(location.RootPath, location.Folder, location.NoteFileName ?? "");
            string relative = Path.Combine(new DirectoryInfo(location.RootPath).Name, location.Folder, location.NoteFileName ?? "");
            var pathLabel = Ui.Text(relative, 12, muted: true); pathLabel.ToolTip = path; pathLabel.Margin = new Thickness(0); info.Children.Add(pathLabel);
            card.Children.Add(layout);
            var checkResult = Ui.Feedback(card);
            if (destinationChecks.TryGetValue(destination.Id, out var previous))
            { checkResult.Text = previous.Message; checkResult.Visibility = Visibility.Visible; checkResult.Foreground = previous.Problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted; }
            Button? check = null;
            check = Ui.IconAction(Symbol.Check, "Check destination", async () =>
            {
                check!.IsEnabled = false; checkResult.Visibility = Visibility.Visible; checkResult.Foreground = Ui.Muted; checkResult.Text = "Checking…";
                string message; bool problem;
                try
                {
                    var current = await Task.Run(() => destination.Mode == WriteModes.ExistingNote
                        ? SafeVault.AuthorizeExisting(destination.Id, location.RootPath, location.Folder, location.NoteFileName!)
                        : SafeVault.Authorize(destination.Id, location.RootPath, location.Folder));
                    problem = current.RootIdentity != location.RootIdentity || current.FolderIdentity != location.FolderIdentity;
                    message = problem ? "Folder replaced · Add it again"
                        : "Folder found · No write test";
                    checkResult.ToolTip = "Checks reachability and authorized folder identity only. No note is written; writing and sync are not tested.";
                }
                catch (BeamKeepException ex)
                {
                    problem = true; message = ex.Code switch
                    {
                        "DESTINATION_BUSY" => "The note is busy. Wait for your editor to finish saving, then check again.",
                        "INVALID_NOTE_ENCODING" => "The note is not UTF-8 text. Save a UTF-8 copy and choose it again.",
                        "NOTE_TOO_LARGE" => "The note exceeds 16 MiB. Choose a smaller note.",
                        _ => "The destination is unavailable or unsupported. Check that it exists and is a normal local folder or note."
                    };
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                { problem = true; message = "The destination could not be checked. Check its location and permissions, then try again."; }
                destinationChecks[destination.Id] = (message, problem); checkResult.Text = message;
                checkResult.Foreground = problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted; check.IsEnabled = true;
            });
            var setDefault = Ui.IconAction(Symbol.Star, isDefault ? "Default destination" : "Use as default", () => { if (Commit(c => c with { Routing = c.Routing with { DefaultDestinationId = destination.Id } }, $"Default: {destination.Label}")) Render(); }, isDefault ? "Default" : null);
            setDefault.IsEnabled = !isDefault && editor.CanSave;
            var remove = Ui.IconAction(Symbol.Remove, "Remove destination", () =>
            {
                if (MessageBox.Show(this, $"Remove {destination.Label} and its website rules?\n\nYour notes will remain where they are.", "Remove destination", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                if (Commit(c => new(c.Routing with
                {
                    Destinations = c.Routing.Destinations.Where(d => d.Id != destination.Id).ToArray(),
                    Rules = c.Routing.Rules.Where(r => r.DestinationId != destination.Id).ToArray(),
                    DefaultDestinationId = c.Routing.DefaultDestinationId == destination.Id ? null : c.Routing.DefaultDestinationId
                }, c.Locations.Where(l => l.DestinationId != destination.Id).ToArray()), "Place removed · Notes kept")) Render();
            }, danger: true); remove.IsEnabled = editor.CanSave;
            var actions = Ui.Actions(check, setDefault, remove); actions.VerticalAlignment = VerticalAlignment.Center; actions.Margin = new Thickness(0); Grid.SetColumn(actions, 1); layout.Children.Add(actions);
            list.Children.Add(Ui.Section(card));
        }
    }

    bool AddDestination(string label, string mode, TextBlock error)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Trim().Length > 200) { Ui.Error(error, "Enter a destination name of 1–200 characters."); return false; }
        var root = new OpenFolderDialog { Title = "Step 1 of 2 • Choose your existing vault or note folder" };
        if (root.ShowDialog(this) != true) return false;
        try
        {
            var id = Guid.NewGuid().ToString("N"); DestinationLocation location;
            if (mode == WriteModes.ExistingNote)
            {
                var note = new OpenFileDialog { Title = "Step 2 of 2 • Choose an existing Markdown note inside the vault", InitialDirectory = root.FolderName, Filter = "Markdown notes (*.md)|*.md", CheckFileExists = true, Multiselect = false };
                if (note.ShowDialog(this) != true) return false;
                var relative = Path.GetRelativePath(root.FolderName, Path.GetDirectoryName(note.FileName)!); if (relative == ".") relative = "";
                location = SafeVault.AuthorizeExisting(id, root.FolderName, relative, Path.GetFileName(note.FileName));
            }
            else
            {
                var folder = new OpenFolderDialog { Title = "Step 2 of 2 • Choose a capture folder inside the vault", InitialDirectory = root.FolderName };
                if (folder.ShowDialog(this) != true) return false;
                var relative = Path.GetRelativePath(root.FolderName, folder.FolderName); if (relative == ".") relative = "";
                location = SafeVault.Authorize(id, root.FolderName, relative);
            }
            return Commit(c => new(c.Routing with { Destinations = [.. c.Routing.Destinations, new DestinationProfile(id, label.Trim(), LocalMarkdownAdapter.Id, mode)] }, [.. c.Locations, location]), $"{label.Trim()} added. Set it as default or use it in a website rule.", error);
        }
        catch (BeamKeepException ex)
        {
            Ui.Error(error, ex.Code switch
            {
                "INVALID_NOTE_ENCODING" => "This note is not UTF-8 text. Save a UTF-8 Markdown copy, then choose it again. Nothing was changed.",
                "NOTE_TOO_LARGE" => "This note exceeds 16 MiB. Choose a smaller note. Nothing was changed.",
                "DESTINATION_BUSY" => "The note is busy. Wait for your editor to finish saving, then choose it again.",
                _ => "Choose an existing local NTFS folder or UTF-8 .md note inside the vault, without links or cloud placeholders. Check local permissions."
            }); return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { Ui.Error(error, "This destination could not be authorized. Check its location and local permissions, then choose it again."); return false; }
    }
}
