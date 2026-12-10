using System.Diagnostics;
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
    readonly Dictionary<string, DestinationCheckRecord> destinationChecks = [];
    readonly Dictionary<string, string> testNotes = [];
    readonly Dictionary<string, (string Message, bool Problem)> testCaptureStatus = [];
    bool addingDestination;

    void LoadDestinationChecks()
    {
        destinationChecks.Clear();
        foreach (var kv in checkStore.Load())
            destinationChecks[kv.Key] = kv.Value;
    }

    void Destinations()
    {
        Heading("Places");
        if (editor.LoadError is not null)
        {
            AddCorruptSettingsBanner();
            return;
        }
        if (Config.Routing.Destinations.Count > 0)
        {
            var addPlace = Ui.IconAction(Symbol.Add, "Add a destination", () => { addingDestination = true; Render(); pageScroll.ScrollToBottom(); }, "_Add a place", true);
            addPlace.Tag = "dest:add";
            content.Children.Add(addPlace);
        }
        var list = new StackPanel();
        if (Config.Routing.Destinations.Count > 3 || destinationFilterDraft.Length > 0)
        {
            var search = Ui.Input(content, "_Find", destinationFilterDraft);
            search.Tag = "dest:find";
            search.TextChanged += (_, _) => { destinationFilterDraft = search.Text; RenderDestinationList(list); };
        }
        content.Children.Add(list); RenderDestinationList(list);
        if (Config.Routing.Destinations.Count > 0 && !addingDestination) return;
        var form = new StackPanel { IsEnabled = editor.CanSave };
        form.Children.Add(Ui.Text("Add a place", 20, true));
        var name = Ui.Input(form, "_Name", destinationNameDraft); name.MaxLength = 200;
        name.ToolTip = "A name to recognize in the browser, such as Reading log";
        var detail = Ui.Text(WriteModes.Find(destinationModeDraft).Description + " " + WriteModes.Find(destinationModeDraft).Detail, 13, muted: true);
        var error = Ui.Text("", 13); error.Visibility = Visibility.Collapsed;
        System.Windows.Automation.AutomationProperties.SetLiveSetting(error, System.Windows.Automation.AutomationLiveSetting.Polite);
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
        form.Children.Add(modes);
        form.Children.Add(error);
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
            checkResult.Tag = $"dest:checkResult:{destination.Id}";
            if (checkingDestinationIds.Contains(destination.Id))
            {
                checkResult.Text = "Checking…";
                checkResult.Visibility = Visibility.Visible;
                checkResult.Foreground = Ui.Muted;
            }
            else if (destinationChecks.TryGetValue(destination.Id, out var previous))
            {
                checkResult.Text = $"Last checked {previous.CheckedAtUtc.ToLocalTime():g} · {previous.Message}";
                checkResult.Visibility = Visibility.Visible;
                checkResult.Foreground = previous.Problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted;
                checkResult.ToolTip = "Checks reachability and authorized folder identity only. No note is written; writing and sync are not tested.";
            }
            var testResult = Ui.Feedback(card);
            testResult.Tag = $"dest:testResult:{destination.Id}";
            if (sendingTestDestinationIds.Contains(destination.Id))
            {
                testResult.Text = "Writing test note…";
                testResult.Visibility = Visibility.Visible;
                testResult.Foreground = Ui.Muted;
            }
            else if (testCaptureStatus.TryGetValue(destination.Id, out var testStatus))
            {
                testResult.Text = testStatus.Message;
                testResult.Visibility = Visibility.Visible;
                testResult.Foreground = testStatus.Problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted;
            }
            Button? check = null;
            check = Ui.IconAction(Symbol.Check, "Check destination · " + destination.Label, async () =>
            {
                if (!checkingDestinationIds.Add(destination.Id)) return;
                int startEpoch = settingsEpoch;
                check!.IsEnabled = false;
                checkResult.Visibility = Visibility.Visible;
                checkResult.Foreground = Ui.Muted;
                checkResult.Text = "Checking…";
                Ui.Announce(checkResult);
                long checkStarted = Stopwatch.GetTimestamp();
                try
                {
                    string message; bool problem;
                    try
                    {
                        var current = await AuthorizeDestinationAsync(destination, location);
                        problem = current.RootIdentity != location.RootIdentity || current.FolderIdentity != location.FolderIdentity;
                        message = problem
                            ? (destination.Mode == WriteModes.ExistingNote ? "Note or folder replaced · Add it again" : "Folder replaced · Add it again")
                            : (destination.Mode == WriteModes.ExistingNote ? "Note found · No write test" : "Folder found · No write test");
                    }
                    catch (BeamKeepException ex)
                    {
                        DiagnosticLog.Record(store.DataDirectory, "app", "destination.auth-failed", durationMs: ElapsedMs(checkStarted), detailCode: ex.Code);
                        problem = true; message = SettingsMessages.DestinationCheckRefused(ex.Code);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                    {
                        DiagnosticLog.Record(store.DataDirectory, "app", "destination.auth-failed", durationMs: ElapsedMs(checkStarted));
                        problem = true; message = SettingsMessages.DestinationCheckFailed;
                    }
                    catch (Exception)
                    {
                        DiagnosticLog.Record(store.DataDirectory, "app", "destination.auth-failed", durationMs: ElapsedMs(checkStarted));
                        problem = true; message = SettingsMessages.DestinationCheckFailed;
                    }
                    if (startEpoch != settingsEpoch || !Config.Routing.Destinations.Any(d => d.Id == destination.Id))
                        return;
                    var checkedAt = DateTimeOffset.UtcNow;
                    bool timestampSaved = true;
                    long recordStarted = Stopwatch.GetTimestamp();
                    try { checkStore.Record(destination.Id, message, problem, checkedAt); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BeamKeepException or ArgumentException)
                    {
                        timestampSaved = false;
                        DiagnosticLog.Record(store.DataDirectory, "app", "checks.save-failed", durationMs: ElapsedMs(recordStarted), detailCode: ex is BeamKeepException bk ? bk.Code : null);
                    }
                    string checkMessage = timestampSaved ? message : message + " · Timestamp not saved";
                    destinationChecks[destination.Id] = new(checkedAt, checkMessage, problem);
                    Notify($"{destination.Label} · {checkMessage}", problem);
                }
                finally
                {
                    checkingDestinationIds.Remove(destination.Id);
                    if (page == SettingsPage.Destinations) Render();
                }
            });
            check.IsEnabled = !checkingDestinationIds.Contains(destination.Id);
            check.Tag = $"dest:check:{destination.Id}";
            var setDefault = Ui.IconAction(Symbol.Star, isDefault ? "Default destination · " + destination.Label : "Use as default · " + destination.Label, () => { if (Commit(c => ConfigurationCommands.SetDefault(c, destination.Id), $"Default: {destination.Label}")) Render(); }, isDefault ? "Default" : null);
            setDefault.IsEnabled = !isDefault && editor.CanSave;
            setDefault.Tag = $"dest:default:{destination.Id}";
            var remove = Ui.IconAction(Symbol.Remove, "Remove destination · " + destination.Label, () =>
            {
                if (!Confirm($"Remove {destination.Label} and its website rules?\n\nYour notes will remain where they are.", "Remove destination", MessageBoxImage.Question)) return;
                if (Commit(c => ConfigurationCommands.RemoveDestination(c, destination.Id), "Place removed · Notes kept"))
                {
                    settingsEpoch++;
                    checkStore.Remove(destination.Id);
                    destinationChecks.Remove(destination.Id);
                    testNotes.Remove(destination.Id);
                    testCaptureStatus.Remove(destination.Id);
                    Render();
                }
            }, danger: true); remove.IsEnabled = editor.CanSave;
            remove.Tag = $"dest:remove:{destination.Id}";
            var actions = Ui.Actions(check, setDefault, remove); actions.VerticalAlignment = VerticalAlignment.Center; actions.Margin = new Thickness(0); Grid.SetColumn(actions, 1); layout.Children.Add(actions);

            if (destination.Mode != WriteModes.ExistingNote)
            {
                Button? sendTest = null;
                Button? removeTest = null;
                sendTest = Ui.Action("Send test capture", async () =>
                {
                    if (!sendingTestDestinationIds.Add(destination.Id)) return;
                    int startEpoch = settingsEpoch;
                    int revision = Config.Routing.Revision;
                    Guid opId = Guid.NewGuid();
                    sendTest!.IsEnabled = false;
                    if (removeTest is not null) removeTest.IsEnabled = false;
                    testResult.Visibility = Visibility.Visible;
                    testResult.Foreground = Ui.Muted;
                    testResult.Text = "Writing test note…";
                    Ui.Announce(testResult);
                    long started = Stopwatch.GetTimestamp();
                    try
                    {
                        var (writeResult, fileName) = await DeliverTestCaptureAsync(destination, location, revision, opId);
                        if (writeResult.Status != ProtocolStatus.Confirmed || fileName is null)
                        {
                            DiagnosticLog.Record(store.DataDirectory, "app", "capture.test-failed", durationMs: ElapsedMs(started), correlationId: opId.ToString("N"), detailCode: writeResult.ErrorCode);
                        }
                        if (startEpoch != settingsEpoch || !Config.Routing.Destinations.Any(d => d.Id == destination.Id))
                            return;
                        if (writeResult.Status == ProtocolStatus.Confirmed && fileName is not null)
                        {
                            testNotes[destination.Id] = fileName;
                            testCaptureStatus[destination.Id] = ($"Test note saved ({fileName}) · Safe to remove", false);
                            Notify($"Test note saved to {destination.Label}");
                        }
                        else
                        {
                            string err = SettingsMessages.CaptureOutcomeMessage(writeResult.Status, writeResult.ErrorCode);
                            testCaptureStatus[destination.Id] = (err, true);
                            Notify(writeResult.Status switch
                            {
                                ProtocolStatus.Unknown => "Test capture outcome unknown · Check your folder",
                                ProtocolStatus.Partial => "Test capture partially written · Check your folder",
                                _ => "Test note was not saved"
                            }, true);
                        }
                    }
                    catch (Exception ex)
                    {
                        DiagnosticLog.Record(store.DataDirectory, "app", "capture.test-failed", durationMs: ElapsedMs(started), correlationId: opId.ToString("N"), detailCode: ex is BeamKeepException bk ? bk.Code : null);
                        if (startEpoch == settingsEpoch && Config.Routing.Destinations.Any(d => d.Id == destination.Id))
                        {
                            testCaptureStatus[destination.Id] = ("Capture was not saved. Check the destination and try again.", true);
                            Notify("Test note was not saved", true);
                        }
                    }
                    finally
                    {
                        sendingTestDestinationIds.Remove(destination.Id);
                        if (page == SettingsPage.Destinations) Render();
                    }
                });
                sendTest.IsEnabled = !sendingTestDestinationIds.Contains(destination.Id);
                System.Windows.Automation.AutomationProperties.SetName(sendTest, "Send test capture · " + destination.Label);
                sendTest.Tag = $"dest:sendTest:{destination.Id}";
                var testButtons = new List<UIElement> { sendTest };
                if (testNotes.TryGetValue(destination.Id, out var createdTestFile))
                {
                    removeTest = Ui.Action("Remove test note", () =>
                    {
                        if (sendingTestDestinationIds.Contains(destination.Id)) return;
                        long started = Stopwatch.GetTimestamp();
                        try
                        {
                            bool deleted = SafeVault.DeleteTestNote(location, createdTestFile);
                            testNotes.Remove(destination.Id);
                            testCaptureStatus[destination.Id] = (deleted ? "Test note removed" : "Test note already absent", false);
                            Notify("Test note removed");
                            Render();
                        }
                        catch (BeamKeepException ex)
                        {
                            DiagnosticLog.Record(store.DataDirectory, "app", "destination.test-delete-failed", durationMs: ElapsedMs(started), detailCode: ex.Code);
                            string err = SettingsMessages.DestinationCheckRefused(ex.Code);
                            testCaptureStatus[destination.Id] = (err, true);
                            Ui.Error(testResult, err);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            DiagnosticLog.Record(store.DataDirectory, "app", "destination.test-delete-failed", durationMs: ElapsedMs(started));
                            testCaptureStatus[destination.Id] = ("Test note could not be removed.", true);
                            Ui.Error(testResult, "Test note could not be removed.");
                        }
                    }, danger: true);
                    removeTest.IsEnabled = !sendingTestDestinationIds.Contains(destination.Id);
                    System.Windows.Automation.AutomationProperties.SetName(removeTest, "Remove test note · " + destination.Label);
                    removeTest.Tag = $"dest:removeTest:{destination.Id}";
                    testButtons.Add(removeTest);
                }
                card.Children.Add(Ui.Actions(testButtons.ToArray()));
            }
            else
            {
                var existingHint = Ui.Text("One note appends to your existing file; use Check destination to verify without editing it.", 12, muted: true);
                existingHint.Margin = new Thickness(0, 4, 0, 0);
                card.Children.Add(existingHint);
            }
            list.Children.Add(Ui.Section(card));
        }
    }

    bool AddDestination(string label, string mode, TextBlock error)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Trim().Length > 200) { Ui.Error(error, "Enter a destination name of 1–200 characters."); return false; }
        var root = new OpenFolderDialog { Title = "Step 1 of 2 • Choose your existing vault or note folder" };
        if (root.ShowDialog(this) != true) return false;
        long started = 0;
        try
        {
            var id = Guid.NewGuid().ToString("N"); DestinationLocation location;
            if (mode == WriteModes.ExistingNote)
            {
                var note = new OpenFileDialog { Title = "Step 2 of 2 • Choose an existing Markdown note inside the vault", InitialDirectory = root.FolderName, Filter = "Markdown notes (*.md)|*.md", CheckFileExists = true, Multiselect = false };
                if (note.ShowDialog(this) != true) return false;
                started = Stopwatch.GetTimestamp();
                var relative = Path.GetRelativePath(root.FolderName, Path.GetDirectoryName(note.FileName)!); if (relative == ".") relative = "";
                location = SafeVault.AuthorizeExisting(id, root.FolderName, relative, Path.GetFileName(note.FileName));
            }
            else
            {
                var folder = new OpenFolderDialog { Title = "Step 2 of 2 • Choose a capture folder inside the vault", InitialDirectory = root.FolderName };
                if (folder.ShowDialog(this) != true) return false;
                started = Stopwatch.GetTimestamp();
                var relative = Path.GetRelativePath(root.FolderName, folder.FolderName); if (relative == ".") relative = "";
                location = SafeVault.Authorize(id, root.FolderName, relative);
            }
            return Commit(c => ConfigurationCommands.AddDestination(c, new DestinationProfile(id, label.Trim(), LocalMarkdownAdapter.Id, mode), location), $"{label.Trim()} added. Set it as default or use it in a website rule.", error);
        }
        catch (BeamKeepException ex)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "destination.auth-failed", durationMs: started == 0 ? 0 : ElapsedMs(started), detailCode: ex.Code);
            Ui.Error(error, SettingsMessages.DestinationAuthorizationRefused(ex.Code)); return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            DiagnosticLog.Record(store.DataDirectory, "app", "destination.auth-failed", durationMs: started == 0 ? 0 : ElapsedMs(started));
            Ui.Error(error, SettingsMessages.DestinationAuthorizationFailed); return false;
        }
    }
}
