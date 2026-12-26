// Licensed under the Apache License 2.0.
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;

namespace Imaguncula;

internal sealed partial class AboutWindow : Window
{
    private readonly string _magick;

    public static void ShowFor(Window owner, string magick) => new AboutWindow(magick) { Owner = owner }.ShowDialog();

    private AboutWindow(string magick)
    {
        InitializeComponent();
        _magick = magick;
        WindowIcon.Follow(this);
        bool dark = Imaguncula.Look.Palette.Dark;
        Icon48.Source = WindowIcon.Picture(!dark, 48);
        Mark.Fill = dark ? Brushes.White : Brushes.Black;
        Version.Text = $"Version {Feedback.Version}, built {Feedback.BuildDate}";
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private void OnFeedback(object sender, RoutedEventArgs e) => Open(Feedback.Link(_magick));

    private void OnErlbon(object sender, RoutedEventArgs e) => Open(Feedback.Erlbon);

    private void OnLink(object sender, RequestNavigateEventArgs e) => Open(e.Uri.AbsoluteUri);

    private void Open(string page)
    {
        try { Process.Start(new ProcessStartInfo(page) { UseShellExecute = true }); }
        catch (Win32Exception x) { Note.Text = "Windows could not open the page. " + x.Message; }
    }
}
