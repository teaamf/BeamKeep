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
        catch (BeamKeepException ex) when (ex.Code == ErrorCodes.SetupRequired) { CanSave = true; }
        catch (Exception ex) when (ex is BeamKeepException or IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { LoadError = ErrorCodes.InvalidConfiguration; }
    }
    public void Reload()
    {
        var next = store.Load();
        Current = next; savedRevision = next.Routing.Revision;
        CanSave = true; LoadError = null; history.Clear();
    }
    public bool ReloadOrSetup()
    {
        try
        {
            Reload();
            return true;
        }
        catch (BeamKeepException ex) when (ex.Code == ErrorCodes.SetupRequired)
        {
            Current = new(new(1, 1, [], [], null), []);
            savedRevision = 0;
            CanSave = true;
            LoadError = null;
            history.Clear();
            return false;
        }
    }
    public PreviousConfigurationSummary InspectPrevious() => store.InspectPrevious();
    public string? RestorePrevious()
    {
        var (_, archivedName) = store.RestorePrevious();
        Reload();
        return archivedName;
    }
    public string? QuarantineUnreadableAndReset()
    {
        string? archivedName = store.ArchiveUnreadableToCorrupt();
        var fresh = new WindowsConfiguration(new(1, 1, [], [], null), []);
        store.Save(fresh, expectedRevision: 0);
        Reload();
        return archivedName;
    }
    public void Commit(Func<WindowsConfiguration, WindowsConfiguration> change)
    {
        if (!CanSave) throw new BeamKeepException(ErrorCodes.InvalidConfiguration);
        var next = change(Current);
        next = next with { Routing = next.Routing with { Revision = checked(Current.Routing.Revision + 1) } };
        Save(next);
        history.Add(Current);
        if (history.Count > 20) history.RemoveAt(0);
        Current = next; savedRevision = next.Routing.Revision;
    }
    public void Undo()
    {
        if (!CanSave || history.Count == 0) throw new BeamKeepException(ErrorCodes.NoUndo);
        var next = history[^1];
        next = next with { Routing = next.Routing with { Revision = checked(Current.Routing.Revision + 1) } };
        Save(next);
        Current = next; savedRevision = next.Routing.Revision;
        history.RemoveAt(history.Count - 1);
    }
    // The revision check re-reads the saved file before replacing it. If that file became
    // malformed or invalid after this editor loaded, the store refuses before writing; report
    // it as a distinct, non-crashing outcome so the window can direct the user to Reload.
    // The edit itself is validated first, so INVALID_CONFIGURATION still means the edit is wrong.
    void Save(WindowsConfiguration next)
    {
        ConfigurationStore.Validate(next);
        try { store.Save(next, savedRevision); }
        catch (JsonException) { throw new BeamKeepException(ErrorCodes.ConfigurationUnreadable); }
        catch (BeamKeepException ex) when (ex.Code == ErrorCodes.InvalidConfiguration) { throw new BeamKeepException(ErrorCodes.ConfigurationUnreadable); }
    }
}
