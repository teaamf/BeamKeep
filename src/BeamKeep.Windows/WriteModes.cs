namespace BeamKeep.Windows;

public sealed record WriteModeOption(string Id, string Label, string Description, string Detail);

// Stored IDs are separate from labels. Shared validation and UI metadata keep
// changing a label from changing a saved destination's behavior.
public static class WriteModes
{
    public const string Create = "create";
    public const string GroupBySource = "append";
    public const string ExistingNote = "append-existing";
    public static IReadOnlyList<WriteModeOption> Options { get; } = Array.AsReadOnly(new[]
    {
        new WriteModeOption(Create, "Create a new note", "Each capture becomes a separate Markdown note in your chosen folder.", "Good for collecting passages you want to organize later."),
        new WriteModeOption(ExistingNote, "Append to an existing note", "Every capture goes to the end of one note you choose, from any website.", "Experimental during active editing or sync. Choose an existing UTF-8 .md file; the note and new capture must fit within 16 MiB. Check appends in a separate vault before using this workflow."),
        new WriteModeOption(GroupBySource, "Group by source", "Captures from the same page go into one BeamKeep-managed note.", "Experimental. Keep the managed content unchanged; edits to it stop further appends. Test this mode in a separate vault.")
    });
    public static bool Supports(string? id) => Options.Any(option => option.Id == id);
    public static WriteModeOption Find(string id) => Options.Single(option => option.Id == id);
}
