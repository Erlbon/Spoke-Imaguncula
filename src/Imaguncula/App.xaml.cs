// Licensed under the Apache License 2.0.
using System.Runtime.InteropServices;
using System.Windows;
using Roda.Common;

namespace Imaguncula;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RodaLanguage.Start(Resources);
        RodaErrors.Catch(this, "Imaguncula", RodaLanguage.Norwegian);
        SetErrorMode(1);   // ImageMagick inherits this: when it cannot start, Imaguncula tells why, not a box from Windows
        Look.Palette.Apply(Resources);
        var window = new MainWindow(e.Args);
        WindowPlace.Remember(window, "Imaguncula");
        window.Show();
    }

    [DllImport("kernel32.dll")] private static extern uint SetErrorMode(uint mode);
}
