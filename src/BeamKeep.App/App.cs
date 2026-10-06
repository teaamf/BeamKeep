using System.Windows;

namespace BeamKeep.App;

public sealed class App : Application
{
    [STAThread] public static void Main() => new App().Run(new SettingsWindow());
}
