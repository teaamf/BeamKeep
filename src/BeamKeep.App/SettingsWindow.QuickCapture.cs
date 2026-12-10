using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using BeamKeep.Core;
using BeamKeep.Windows;

namespace BeamKeep.App;

public sealed partial class SettingsWindow
{
    string quickTextDraft = "";
    string quickTitleDraft = "";
    string quickUrlDraft = "";
    string? quickDestinationIdDraft;
    (string Message, bool Problem)? quickCaptureFeedback;

    sealed record QuickPlaceOption(string? Id, string Label);

    void QuickCapture()
    {
        Heading("Quick capture", "Save a passage directly from Windows without a browser. Clipboard text is read only when you click Paste from clipboard.");
        if (editor.LoadError is not null)
        {
            AddCorruptSettingsBanner();
            return;
        }
        var form = new StackPanel();
        if (Config.Routing.Destinations.Count == 0)
        {
            form.Children.Add(Ui.Text("Add a place before saving a quick capture.", 14, true));
            form.Children.Add(Ui.Actions(Ui.IconAction(Symbol.Add, "Add a destination", () => Navigate(SettingsPage.Destinations), "_Add a place", true)));
            content.Children.Add(Ui.Section(form));
            return;
        }

        var passage = new TextBox
        {
            Text = quickTextDraft,
            Padding = new Thickness(10),
            MinHeight = 110,
            MaxHeight = 260,
            Margin = new Thickness(0, 0, 0, 8),
            MaxLength = Limits.MaxCaptureTextChars,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        passage.Tag = "qc:passage";
        Ui.Field(form, "_Passage", passage);

        var titleBox = Ui.Input(form, "_Title (optional)", quickTitleDraft);
        titleBox.MaxLength = Limits.MaxTitleChars;

        var urlBox = Ui.Input(form, "Source _URL (optional)", quickUrlDraft, "Leave blank for local desktop provenance, or enter an https:// address to apply website rules.");
        urlBox.MaxLength = Limits.MaxUrlChars;

        var options = new List<QuickPlaceOption> { new(null, "Auto (rules or default)") };
        foreach (var d in Config.Routing.Destinations)
            options.Add(new(d.Id, d.Label));
        int selectedIndex = quickDestinationIdDraft is null ? 0 : options.FindIndex(o => o.Id == quickDestinationIdDraft);
        if (selectedIndex < 0) selectedIndex = 0;
        var placeChoice = Ui.Choice(options, "Label", selectedIndex);
        Ui.Field(form, "_Place", placeChoice);

        var feedback = Ui.Feedback(form);
        feedback.Tag = "qc:feedback";
        if (quickCaptureInFlight)
        {
            feedback.Text = "Saving locally…";
            feedback.Visibility = Visibility.Visible;
            feedback.Foreground = Ui.Muted;
        }
        else if (quickCaptureFeedback is { } savedFeedback)
        {
            feedback.Text = savedFeedback.Message;
            feedback.Visibility = Visibility.Visible;
            feedback.Foreground = savedFeedback.Problem && !SystemParameters.HighContrast ? Ui.Brush("#933B35") : Ui.Muted;
        }

        Button? saveButton = null;
        Button? clearButton = null;
        void SyncDrafts()
        {
            quickTextDraft = passage.Text;
            quickTitleDraft = titleBox.Text;
            quickUrlDraft = urlBox.Text;
            quickDestinationIdDraft = (placeChoice.SelectedItem as QuickPlaceOption)?.Id;
            if (saveButton is not null)
                saveButton.IsEnabled = !quickCaptureInFlight && !string.IsNullOrWhiteSpace(passage.Text);
        }

        var pasteButton = Ui.Action("Paste from _clipboard", () =>
        {
            if (quickCaptureInFlight) return;
            long started = Stopwatch.GetTimestamp();
            try
            {
                if (Clipboard.ContainsText())
                {
                    passage.Text = Clipboard.GetText();
                    passage.CaretIndex = passage.Text.Length;
                    passage.Focus();
                    feedback.Visibility = Visibility.Visible;
                    feedback.Foreground = Ui.Muted;
                    feedback.Text = "Pasted from clipboard. Review and click Save note.";
                    quickCaptureFeedback = (feedback.Text, false);
                    Notify("Pasted from clipboard");
                }
                else
                {
                    Ui.Error(feedback, "Clipboard does not contain text.");
                    quickCaptureFeedback = (feedback.Text, true);
                }
            }
            catch (ExternalException)
            {
                DiagnosticLog.Record(store.DataDirectory, "app", "clipboard.busy", durationMs: ElapsedMs(started));
                Ui.Error(feedback, "Clipboard is busy in another app. Try again.", announce: false);
                quickCaptureFeedback = (feedback.Text, true);
                Notify("Clipboard is busy in another app. Try again.", true);
            }
        });
        AutomationProperties.SetName(pasteButton, "Paste from clipboard");
        pasteButton.Tag = "qc:paste";

        saveButton = Ui.Action("_Save note", async () =>
        {
            if (quickCaptureInFlight) return;
            SyncDrafts();
            string text = quickTextDraft;
            string title = quickTitleDraft;
            string url = quickUrlDraft;
            string? selectedId = quickDestinationIdDraft;
            quickCaptureInFlight = true;
            saveButton!.IsEnabled = false;
            pasteButton.IsEnabled = false;
            if (clearButton is not null) clearButton.IsEnabled = false;
            passage.IsEnabled = false;
            titleBox.IsEnabled = false;
            urlBox.IsEnabled = false;
            placeChoice.IsEnabled = false;
            feedback.Visibility = Visibility.Visible;
            feedback.Foreground = Ui.Muted;
            feedback.Text = "Saving locally…";
            Ui.Announce(feedback);

            Guid opId = Guid.NewGuid();
            long started = Stopwatch.GetTimestamp();
            try
            {
                var outcome = await DeliverQuickCaptureAsync(
                    new QuickCaptureRequest(opId, text, title, url, selectedId, DateTimeOffset.UtcNow));

                if (outcome.Status == ProtocolStatus.Confirmed)
                {
                    string msg = $"Saved locally to {outcome.DestinationLabel ?? "destination"}. Cloud sync is separate.";
                    quickTextDraft = "";
                    quickTitleDraft = "";
                    quickUrlDraft = "";
                    quickCaptureFeedback = (msg, false);
                    Notify($"Saved locally to {outcome.DestinationLabel ?? "destination"}");
                    return;
                }

                DiagnosticLog.Record(store.DataDirectory, "app", "capture.quick-failed", durationMs: ElapsedMs(started), correlationId: opId.ToString("N"), detailCode: outcome.ErrorCode);
                string errorText = SettingsMessages.CaptureOutcomeMessage(outcome.Status, outcome.ErrorCode);
                string notifyText = outcome.Status switch
                {
                    ProtocolStatus.Unknown => "Outcome unknown · Check your note",
                    ProtocolStatus.Partial => "Partial save · Check your note",
                    ProtocolStatus.NeedsDestination => "Choose a place before saving",
                    _ => "Not saved"
                };
                quickCaptureFeedback = (errorText, true);
                Notify(notifyText, true);
            }
            catch (Exception ex)
            {
                DiagnosticLog.Record(store.DataDirectory, "app", "capture.quick-failed", durationMs: ElapsedMs(started), correlationId: opId.ToString("N"), detailCode: ex is BeamKeepException bk ? bk.Code : null);
                quickCaptureFeedback = ("Capture was not saved. Check the destination and try again.", true);
                Notify("Not saved", true);
            }
            finally
            {
                quickCaptureInFlight = false;
                if (page == SettingsPage.QuickCapture) Render();
            }
        }, true);
        AutomationProperties.SetName(saveButton, "Save note");
        saveButton.Tag = "qc:save";

        clearButton = Ui.Action("C_lear", () =>
        {
            if (quickCaptureInFlight) return;
            quickTextDraft = "";
            quickTitleDraft = "";
            quickUrlDraft = "";
            quickDestinationIdDraft = null;
            quickCaptureFeedback = null;
            Render();
        });
        AutomationProperties.SetName(clearButton, "Clear quick capture");
        clearButton.Tag = "qc:clear";

        saveButton.IsEnabled = !quickCaptureInFlight && !string.IsNullOrWhiteSpace(passage.Text);
        pasteButton.IsEnabled = !quickCaptureInFlight;
        clearButton.IsEnabled = !quickCaptureInFlight;
        passage.IsEnabled = !quickCaptureInFlight;
        titleBox.IsEnabled = !quickCaptureInFlight;
        urlBox.IsEnabled = !quickCaptureInFlight;
        placeChoice.IsEnabled = !quickCaptureInFlight;

        passage.TextChanged += (_, _) => SyncDrafts();
        titleBox.TextChanged += (_, _) => SyncDrafts();
        urlBox.TextChanged += (_, _) => SyncDrafts();
        placeChoice.SelectionChanged += (_, _) => SyncDrafts();

        form.Children.Add(Ui.Actions(saveButton, pasteButton, clearButton));
        content.Children.Add(Ui.Section(form));
    }
}
