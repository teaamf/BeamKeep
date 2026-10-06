using System.Text.Json;
using BeamKeep.Core;

namespace BeamKeep.Windows;

// A failed load or commit never replaces the editor's snapshot or the last valid
// settings on disk. Revision coordination belongs here, outside presentation.
public sealed class ConfigurationEditor
{
    readonly ConfigurationStore store;
    int savedRevision;
    readonly List<WindowsConfiguration> history = [];
    public int UndoCount => history.Count;
    public WindowsConfiguration Current { get; private set; } = new(new(1, 1, [], [], null), []);
    public bool CanSave { get; private set; }
    public string? LoadError { get; private set; }

    public ConfigurationEditor(ConfigurationStore store)
    {
        this.store = store;
        try { Reload(); }
        catch (BeamKeepException ex) when (ex.Code == "SETUP_REQUIRED") { CanSave = true; }
        catch (Exception ex) when (ex is BeamKeepException or IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { LoadError = "INVALID_CONFIGURATION"; }
    }
    public void Reload()
    {
        var next = store.Load();
        Current = next; savedRevision = next.Routing.Revision;
        CanSave = true; LoadError = null; history.Clear();
    }
    public void Commit(Func<WindowsConfiguration, WindowsConfiguration> change)
    {
        if (!CanSave) throw new BeamKeepException("INVALID_CONFIGURATION");
        var next = change(Current);
        next = next with { Routing = next.Routing with { Revision = checked(Current.Routing.Revision + 1) } };
        store.Save(next, savedRevision);
        history.Add(Current);
        if (history.Count > 20) history.RemoveAt(0);
        Current = next; savedRevision = next.Routing.Revision;
    }
    public void Undo()
    {
        if (!CanSave || history.Count == 0) throw new BeamKeepException("NO_UNDO");
        var next = history[^1];
        next = next with { Routing = next.Routing with { Revision = checked(Current.Routing.Revision + 1) } };
        store.Save(next, savedRevision);
        Current = next; savedRevision = next.Routing.Revision;
        history.RemoveAt(history.Count - 1);
    }
}
