using BeamKeep.Core;

namespace BeamKeep.Windows;

// Settings edits as pure functions (redesign Phase 5): each takes the current configuration
// and returns the next one. The settings window only chooses which command to run; saving,
// revision checks and validation stay in ConfigurationEditor and ConfigurationStore.
public static class ConfigurationCommands
{
    public static WindowsConfiguration SetDefault(WindowsConfiguration c, string destinationId) =>
        c with { Routing = c.Routing with { DefaultDestinationId = destinationId } };

    public static WindowsConfiguration ClearDefault(WindowsConfiguration c) =>
        c with { Routing = c.Routing with { DefaultDestinationId = null } };

    public static WindowsConfiguration AddDestination(WindowsConfiguration c, DestinationProfile destination, DestinationLocation location) =>
        new(c.Routing with { Destinations = [.. c.Routing.Destinations, destination] }, [.. c.Locations, location]);

    // Removing a destination also removes its website rules, its location and, if it was the
    // default, the default. Notes on disk are never touched.
    public static WindowsConfiguration RemoveDestination(WindowsConfiguration c, string destinationId) =>
        new(c.Routing with
        {
            Destinations = c.Routing.Destinations.Where(d => d.Id != destinationId).ToArray(),
            Rules = c.Routing.Rules.Where(r => r.DestinationId != destinationId).ToArray(),
            DefaultDestinationId = c.Routing.DefaultDestinationId == destinationId ? null : c.Routing.DefaultDestinationId
        }, c.Locations.Where(l => l.DestinationId != destinationId).ToArray());

    public static WindowsConfiguration SetRuleEnabled(WindowsConfiguration c, string ruleId, bool enabled) =>
        c with { Routing = c.Routing with { Rules = c.Routing.Rules.Select(r => r.Id == ruleId ? r with { Enabled = enabled } : r).ToArray() } };

    public static WindowsConfiguration RemoveRule(WindowsConfiguration c, string ruleId) =>
        c with { Routing = c.Routing with { Rules = c.Routing.Rules.Where(r => r.Id != ruleId).ToArray() } };

    // Out-of-range moves return the configuration unchanged.
    public static WindowsConfiguration MoveRule(WindowsConfiguration c, string ruleId, int direction)
    {
        var rules = c.Routing.Rules.ToList(); int index = rules.FindIndex(r => r.Id == ruleId); int target = index + direction;
        if (index < 0 || target < 0 || target >= rules.Count) return c;
        (rules[index], rules[target]) = (rules[target], rules[index]); return c with { Routing = c.Routing with { Rules = rules } };
    }

    // A new rule is appended; an edited rule replaces the old one in place and keeps its
    // enabled state.
    public static WindowsConfiguration SaveRule(WindowsConfiguration c, RoutingRule rule, string? existingId) =>
        c with { Routing = c.Routing with { Rules = existingId is null ? [.. c.Routing.Rules, rule] : c.Routing.Rules.Select(r => r.Id == existingId ? rule with { Enabled = r.Enabled } : r).ToArray() } };
}
