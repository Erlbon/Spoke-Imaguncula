// Licensed under the Apache License 2.0.
using System.Windows;

namespace Imaguncula;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Look.Palette.Apply(Resources);
        new MainWindow(e.Args).Show();
    }
}
