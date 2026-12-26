// Licensed under the Apache License 2.0.
using System.Runtime.InteropServices;
using System.Windows;

namespace Imaguncula;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        SetErrorMode(1);   // ImageMagick inherits this: when it cannot start, Imaguncula tells why, not a box from Windows
        Look.Palette.Apply(Resources);
        new MainWindow(e.Args).Show();
    }

    [DllImport("kernel32.dll")] private static extern uint SetErrorMode(uint mode);
}
