using System.IO;
using System.Windows;
using BeamKeep.App;
using BeamKeep.Core;
using BeamKeep.Windows;

namespace BeamKeep.UiReview;

// Actual settings UI against a separate synthetic store, never the user's store.
// UI actions exercise the same editor and routing code used by the product.
internal static class Program
{
    [STAThread] public static void Main(string[] args)
    {
        var workspace = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        if (!File.Exists(Path.Combine(workspace, "src", "BeamKeep.App", "BeamKeep.App.csproj"))) throw new InvalidOperationException("Run the review build from its repository output directory.");
        bool empty = args.Contains("empty");
        var directory = Path.Combine(workspace, "artifacts", "ui-review-2026-10-05", empty ? "empty" : "configured");
        Directory.CreateDirectory(directory);
        var store = new ConfigurationStore(Path.Combine(directory, "state"));
        if (!File.Exists(store.ConfigurationPath))
        {
            if (empty) store.Save(new(new(1, 1, [], [], null), []));
            else
            {
                var vault = Path.Combine(directory, "Research vault");
                foreach (var folder in new[] { "Clippings", "Projects", "Sources" }) Directory.CreateDirectory(Path.Combine(vault, folder));
                File.WriteAllText(Path.Combine(vault, "Projects", "Research log.md"), "# Research log\n\nSynthetic UI review.\n");
                DestinationProfile[] places = [new("review-clippings", "Clippings", Mode: WriteModes.Create), new("review-log", "Research log", Mode: WriteModes.ExistingNote), new("review-sources", "By source", Mode: WriteModes.GroupBySource)];
                DestinationLocation[] locations = [SafeVault.Authorize(places[0].Id, vault, "Clippings"), SafeVault.AuthorizeExisting(places[1].Id, vault, "Projects", "Research log.md"), SafeVault.Authorize(places[2].Id, vault, "Sources")];
                store.Save(new(new(1, 1, places, [new("review-x", "x.example", true, "review-log"), new("review-y", "y.example", false, "review-log"), new("review-s", "sources.example", false, "review-sources")], "review-clippings"), locations));
            }
        }
        var application = new Application();
        var window = new SettingsWindow(store) { Title = "BeamKeep · UI review" };
        if (args.Contains("compact")) { window.Width = 840; window.Height = 620; }
        application.Run(window);
    }
}
