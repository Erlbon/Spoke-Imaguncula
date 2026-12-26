// Licensed under the Apache License 2.0.
// Imaguncula's window: the jobs on the left, before and after in the middle, all the pictures in a strip. The copies are made in the
// background as the user changes things, the picture on the screen first; Save then only has to put them in their folder.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Imaguncula;

internal sealed partial class MainWindow : Window
{
    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.CurrentCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    private readonly ObservableCollection<Picture> _pictures = [];
    private readonly DispatcherTimer _wait = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private Studio? _studio;
    private Settings _settings = Settings.Start;
    private CancellationTokenSource _round = new();
    private Task _working = Task.CompletedTask;
    private CancellationTokenSource? _saving;
    private Task _savingNow = Task.CompletedTask;
    private bool _done;
    private bool _needsRuntime;   // ImageMagick is there, but Windows lacks Microsoft's file for it
    private (Made Made, BitmapSource Seen)? _after;
    private bool _filling;      // the controls are being set from the picture, not by the user
    private string? _savedIn;   // where the last copies went
    private string? _said;      // the outcome of the last save, until something changes

    public MainWindow(IEnumerable<string> start)
    {
        InitializeComponent();
        Size room = Room();
        Width = Math.Min(Width, room.Width);
        Height = Math.Min(Height, room.Height);
        WindowIcon.Follow(this);
        Mark.Source = WindowIcon.Picture(!Imaguncula.Look.Palette.Dark, 24);
        Strip.ItemsSource = _pictures;
        Big.FrameMoved += frame => { if (Current is { } p) Change(p, p.Edit with { Crop = frame }); };
        _wait.Tick += (_, _) => { _wait.Stop(); _working = Round(_working, _round.Token); };
        StateChanged += (_, _) =>
        {
            // A maximized window reaches past the screen by the width of its frame.
            All.Margin = new Thickness(WindowState == WindowState.Maximized ? 15 : 8);
            MaxButton.ToolTip = WindowState == WindowState.Maximized ? "Restore" : "Maximize";
        };
        Application.Current.SessionEnding += (_, _) => _done = true;   // Windows shuts down: waiting would only hold it up
        Loaded += async (_, _) => { await (_working = FindMagick()); Add(start); };
    }

    /// <summary>The free room, without the taskbar, on the screen with the mouse: where CenterScreen opens the window.</summary>
    private Size Room()
    {
        GetCursorPos(out ScreenPoint mouse);
        var screen = new ScreenInfo { Size = Marshal.SizeOf<ScreenInfo>() };
        GetMonitorInfo(MonitorFromPoint(mouse, 2), ref screen);   // 2: the nearest screen
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        return new Size((screen.Work.Right - screen.Work.Left) / dpi.DpiScaleX, (screen.Work.Bottom - screen.Work.Top) / dpi.DpiScaleY);
    }

    private struct ScreenPoint { public int X, Y; }
    private struct ScreenRect { public int Left, Top, Right, Bottom; }
    private struct ScreenInfo { public int Size; public ScreenRect Whole, Work; public int Flags; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out ScreenPoint point);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(ScreenPoint point, int otherwise);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr screen, ref ScreenInfo info);

    /// <summary>Closes at once for the user, and ends when ImageMagick has stopped and the work folder is gone.</summary>
    protected override async void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_done) return;
        e.Cancel = true;
        Hide();
        _saving?.Cancel();
        await _savingNow;
        await Rest();
        _studio?.Dispose();
        _done = true;
        _ = Dispatcher.BeginInvoke(Close);
    }

    private Picture? Current => Strip.SelectedItem as Picture;

    private bool Cropping => CropToggle.IsChecked == true;

    // ---------- ImageMagick ----------

    private async Task FindMagick()
    {
        string? magick = Magick.Find();
        _studio?.Dispose();
        _studio = null;
        _needsRuntime = false;
        string version = "";
        if (magick is not null)
        {
            var studio = new Studio(magick);
            try { version = await studio.Version(); }
            catch (RuntimeMissingException) { _needsRuntime = true; }
            catch (MagickException) { }   // the first picture will tell what is wrong
            if (_needsRuntime) studio.Dispose(); else _studio = studio;
        }
        foreach (UIElement part in new UIElement[] { Adders, Jobs, SaveAll }) part.IsEnabled = _studio is not null;
        GetButton.Visibility = _studio is null ? Visibility.Visible : Visibility.Collapsed;
        VersionRun.Text = version;
        NewerRun.Text = "";
        if (_needsRuntime)
        {
            EmptyText.Text = "One file from Microsoft is missing";
            EmptyMore.Text = "ImageMagick needs Microsoft's Visual C++ runtime, which this PC does not have. It is free, and a download of about 19 MB from Microsoft. Windows asks for your permission to install it.";
            GetButton.Content = "Get it from Microsoft";
            return;
        }
        GetButton.Content = "Get ImageMagick";
        if (_studio is null)
        {
            EmptyText.Text = "ImageMagick is missing";
            EmptyMore.Text = "Imaguncula works with ImageMagick, a free program of its own. It is a download of about 12 MB from ImageMagick's own page on GitHub.";
            return;
        }
        EmptyText.Text = "Drop pictures or a folder here";
        EmptyMore.Text = "Imaguncula makes copies. Your originals stay as they are.";
        // Nothing else keeps Imaguncula's own copy up to date, and ImageMagick mends security faults often.
        if (Path.GetDirectoryName(magick) == Magick.OwnFolder && File.GetCreationTimeUtc(magick!) < DateTime.UtcNow.AddDays(-30)) NewerRun.Text = "Get the newest";
    }

    private async void OnGet(object sender, RoutedEventArgs e)
    {
        GetButton.IsEnabled = false;
        Tell("");
        await Rest();
        string what = _needsRuntime ? "Microsoft's file" : "ImageMagick";
        var progress = new Progress<double>(share => EmptyMore.Text = share < 1 || !_needsRuntime ? $"Getting {what}: {share:0%}" : "Windows installs Microsoft's file. Say yes when it asks.");
        try
        {
            await (_needsRuntime ? GetRuntime.Run(progress, default) : GetMagick.Run(progress, default));
        }
        catch (Exception x) when (x is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException or Win32Exception)
        {
            string why = x is Win32Exception { NativeErrorCode: 1223 }   // no to Windows' question
                ? "Nothing was installed, because Windows did not get your permission. You can try again."
                : $"{what} did not arrive. {x.Message}";
            Tell(why);
            if (_studio is null) EmptyMore.Text = why;
            return;
        }
        finally { GetButton.IsEnabled = true; }
        await (_working = FindMagick());
        foreach (Picture p in _pictures)
        {
            // The finished copies went with the old work folder.
            p.Made = null;
            if (p is Page page) page.Built = null;
        }
        Again();
    }

    // ---------- the list ----------

    private void Add(IEnumerable<string> paths)
    {
        if (_studio is null) return;
        var files = new List<string>();
        int skipped = 0;
        foreach (string path in paths)
        {
            if (!Directory.Exists(path)) { if (File.Exists(path)) files.Add(Path.GetFullPath(path)); continue; }
            string[] all;
            try { all = Directory.GetFiles(path); }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { Tell($"Windows could not open the folder. {x.Message}"); continue; }
            string[] pictures = [.. all.Where(f => Reasons.PictureEndings.Contains(Path.GetExtension(f))).Order(ByName)];
            files.AddRange(pictures);
            skipped += all.Length - pictures.Length;
        }
        List<string> fresh = [.. files.Distinct(StringComparer.OrdinalIgnoreCase).Where(f => !_pictures.Any(p => p is not Page && p.Path.Equals(f, StringComparison.OrdinalIgnoreCase)))];
        foreach (string f in fresh) _pictures.Add(new Picture(f));
        if (Current is null && _pictures.Count > 0) Strip.SelectedIndex = 0;
        Again();
        if (skipped > 0) Tell(skipped == 1 ? "1 file in the folder is not a picture and was left out." : $"{skipped} files in the folder are not pictures and were left out.");
    }

    private void OnAddPictures(object sender, RoutedEventArgs e)
    {
        var ask = new OpenFileDialog
        {
            Title = "Add pictures", Multiselect = true,
            Filter = $"Pictures|{string.Join(';', Reasons.PictureEndings.Select(x => "*" + x))}|All files|*.*",
        };
        if (ask.ShowDialog(this) == true) Add(ask.FileNames);
    }

    private void OnAddFolder(object sender, RoutedEventArgs e)
    {
        var ask = new OpenFolderDialog { Title = "Add a folder" };
        if (ask.ShowDialog(this) == true) Add([ask.FolderName]);
    }

    protected override void OnDrop(DragEventArgs e)
    {
        if (_saving is null && e.Data.GetData(DataFormats.FileDrop) is string[] paths) Add(paths);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        e.Effects = _studio is not null && _saving is null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnTogether(object sender, RoutedEventArgs e)
    {
        List<Picture> members = [.. _pictures.Where(p => p is not Page && p.Trouble is null)];
        var page = new Page(members, Path.Combine(Path.GetDirectoryName(members[0].Path)!, "Together.png"));
        _pictures.Add(page);
        Strip.SelectedItem = page;
        Strip.ScrollIntoView(page);
    }

    private void OnRemove(object sender, RoutedEventArgs e) => Remove((Picture)((FrameworkElement)sender).DataContext);

    private void OnStripKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && Current is { } p && _saving is null) Remove(p);
    }

    private void Remove(Picture p)
    {
        int at = _pictures.IndexOf(p);
        bool shown = Current == p;
        _pictures.RemoveAt(at);
        if (shown && _pictures.Count > 0) Strip.SelectedIndex = Math.Min(at, _pictures.Count - 1);
        Again();
    }

    private void OnPicked(object sender, SelectionChangedEventArgs e)
    {
        _filling = true;
        CropToggle.IsChecked = false;
        CropRow.Visibility = Visibility.Collapsed;
        if (Current is Page page)
        {
            Pick(ColumnChoices, page.Layout.Columns.ToString(CultureInfo.InvariantCulture));
            Pick(PageChoices, page.Layout.Shape.ToString());
            BlackTick.IsChecked = page.Layout.Black;
        }
        _filling = false;
        ShowPicture();
        Again();
    }

    private static void Pick(Panel choices, string? tag)
    {
        foreach (RadioButton b in choices.Children) b.IsChecked = (string)b.Tag == tag;
    }

    // ---------- what the user changes ----------

    private void OnSize(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        int size = int.Parse((string)((RadioButton)sender).Tag, CultureInfo.InvariantCulture);
        OwnRow.Visibility = size < 0 ? Visibility.Visible : Visibility.Collapsed;
        Change(_settings with { Longest = size < 0 ? (int)OwnSlider.Value : size });
    }

    private void OnSlider(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        Change(sender == QualitySlider ? _settings with { Quality = (int)e.NewValue } : _settings with { Longest = (int)e.NewValue });
    }

    private void OnType(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        SaveType type = Enum.Parse<SaveType>((string)((RadioButton)sender).Tag);
        QualityRow.Visibility = type == SaveType.Png ? Visibility.Collapsed : Visibility.Visible;
        PngNote.Visibility = type == SaveType.Png ? Visibility.Visible : Visibility.Collapsed;
        Change(_settings with { Type = type });
    }

    private void OnPlace(object sender, RoutedEventArgs e)
    {
        PlaceNote.Visibility = PlaceTick.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        Change(_settings with { LeaveOutPlace = PlaceTick.IsChecked == true });
    }

    private void Change(Settings settings)
    {
        _settings = settings;
        OwnText.Text = $"Longest side: {settings.Longest} pixels";
        Again();
    }

    private void Change(Picture p, Edit edit)
    {
        p.Edit = edit;
        ShowPicture();
        Again();
    }

    private void OnTurnLeft(object sender, RoutedEventArgs e) => Change(Current!, Current!.Edit.Turned(false));

    private void OnTurnRight(object sender, RoutedEventArgs e) => Change(Current!, Current!.Edit.Turned(true));

    private void OnMirror(object sender, RoutedEventArgs e) => Change(Current!, Current!.Edit.Mirrored());

    private void OnLight(object sender, RoutedEventArgs e) => Change(Current!, Current!.Edit with { BetterLight = LightToggle.IsChecked == true });

    private void OnLightAll(object sender, RoutedEventArgs e)
    {
        foreach (Picture p in _pictures) p.Edit = p.Edit with { BetterLight = Current!.Edit.BetterLight };
        Again();
    }

    private void OnCrop(object sender, RoutedEventArgs e)
    {
        _filling = true;
        CropRow.Visibility = Cropping ? Visibility.Visible : Visibility.Collapsed;
        // A crop made earlier has no shape any more; it can be changed freely.
        Pick(CropChoices, Current!.Edit.Crop is null ? "whole" : "free");
        Big.Ratio = null;
        _filling = false;
        ShowPicture();
        Again();
    }

    private void OnShape(object sender, RoutedEventArgs e)
    {
        if (_filling || Current is not { } p) return;
        string shape = (string)((RadioButton)sender).Tag;
        (double w, double h) = Turned(p);
        Big.Ratio = null;
        if (shape == "whole") { Change(p, p.Edit with { Crop = null }); return; }
        if (shape == "free") { Change(p, p.Edit with { Crop = p.Edit.Crop ?? new Crop(0.1, 0.1, 0.8, 0.8) }); return; }
        double ratio = double.Parse(shape, CultureInfo.InvariantCulture);
        Big.Ratio = h > w ? 1 / ratio : ratio;
        Change(p, p.Edit with { Crop = Stage.Largest(Big.Ratio.Value, w, h) });
    }

    private void OnColumns(object sender, RoutedEventArgs e) => ChangePage(l => l with { Columns = int.Parse((string)((RadioButton)sender).Tag, CultureInfo.InvariantCulture) });

    private void OnPageShape(object sender, RoutedEventArgs e) => ChangePage(l => l with { Shape = Enum.Parse<PageShape>((string)((RadioButton)sender).Tag) });

    private void OnBlack(object sender, RoutedEventArgs e) => ChangePage(l => l with { Black = BlackTick.IsChecked == true });

    private void ChangePage(Func<Layout, Layout> how)
    {
        if (_filling || Current is not Page page) return;
        page.Layout = how(page.Layout);
        page.Edit = page.Edit with { Crop = null };   // the page gets another shape
        Again();
    }

    private static (double, double) Turned(Picture p) => p.Edit.Turn % 2 == 0 ? (p.Width, p.Height) : (p.Height, p.Width);

    // ---------- the background work ----------

    /// <summary>Something changed: what runs now is out of date, and a new round starts when the user has stopped for a moment.</summary>
    private void Again()
    {
        _said = null;
        _round.Cancel();
        _round = new CancellationTokenSource();
        _wait.Stop();
        if (_studio is not null && _saving is null) _wait.Start();
        ShowSums();
    }

    /// <summary>Stops the background work and waits until it has stopped.</summary>
    private async Task Rest()
    {
        _wait.Stop();
        _round.Cancel();
        await _working;
    }

    private async Task Round(Task before, CancellationToken stop)
    {
        await before;
        try
        {
            if (Current is { } first)
            {
                await Do(first, stop);
                if (Current == first && first.Made is { } made && first.Trouble is null && _after?.Made != made)
                {
                    _after = (made, await _studio!.See(made, stop));
                    ShowPicture();
                }
            }
            foreach (Picture p in _pictures.ToList()) await Do(p, stop);
        }
        catch (OperationCanceledException) { }
        catch (MagickException e) { Tell(e.Message); }
    }

    private async Task Do(Picture p, CancellationToken stop)
    {
        // A file that could not be read is not tried again and again. A page is: its pictures may have changed.
        if (p.Trouble is not null && p.Read is null && p is not Page) return;
        try
        {
            await _studio!.Read(p, stop);
            if (Current == p) ShowPicture();
            // While the frame of a crop is dragged, only the frame matters.
            if (!(Current == p && Cropping)) await _studio.Make(p, _settings, stop);
            p.Trouble = null;
        }
        catch (MagickException e) { p.Trouble = e.Message; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { p.Trouble = $"Windows could not open the file. {e.Message}"; }
        if (Current == p) ShowPicture();
        ShowSums();
    }

    // ---------- what the window shows ----------

    private void ShowPicture()
    {
        Picture? p = Current;
        bool ready = p?.Before is not null && p.Trouble is null;
        Empty.Visibility = ready ? Visibility.Collapsed : Visibility.Visible;
        ThisHeading.IsEnabled = ready && _saving is null;
        PageRow.Visibility = p is Page ? Visibility.Visible : Visibility.Collapsed;
        FramesNote.Visibility = ready && p!.Frames > 1 ? Visibility.Visible : Visibility.Collapsed;
        LightToggle.IsChecked = p?.Edit.BetterLight ?? false;
        if (p is null || !ready)
        {
            Big.Compare(null, null);
            if (_studio is null) return;
            EmptyText.Text = p is null ? "Drop pictures or a folder here" : p.Trouble is null ? "Reading the picture" : $"{p.Name} is left out";
            EmptyMore.Text = p is null ? "Imaguncula makes copies. Your originals stay as they are." : p.Trouble ?? "";
            return;
        }

        MirrorToggle.IsChecked = p.Edit.Mirror;
        FramesNote.Text = $"This file holds several pictures or layers ({p.Frames}). The copy has only the first picture, or the layers as one. Imaguncula never puts this original in the Recycle Bin.";
        CropNote.Text = p.Edit.Crop is null ? "Pick a shape." : "Drag the frame, or its sides and corners. Press Crop again to see the result.";

        if (Cropping)
        {
            Big.Cut(Picture.Shown(p.Before!, p.Edit, false), p.Edit.Crop ?? new Crop(0, 0, 1, 1));
            return;
        }
        BitmapSource before = Picture.Shown(p.Before!, p.Edit, true);
        (double w, double h) = Turned(p);
        if (p.Edit.Crop is { } c) (w, h) = (w * c.Width, h * c.Height);
        Big.LeftTag = Lines("Before", w, h, p.Bytes);
        // The last finished copy stays on the screen while a new one is made, as long as it has the same shape.
        bool fits = _after is { } a && p.Made == a.Made && Math.Abs((double)a.Seen.PixelWidth / a.Seen.PixelHeight - w / h) < 0.02;
        if (fits) Big.RightTag = Lines("After", p.Made!.Width, p.Made.Height, p.Made.Bytes);
        Big.Compare(before, fits ? _after!.Value.Seen : null);
    }

    private static string Lines(string what, double w, double h, long bytes) => $"{what}: {w:0} × {h:0}" + (bytes > 0 ? $"\n{Sizes.Text(bytes)}" : "");

    private void ShowSums()
    {
        List<Picture> good = Good();
        int left = _pictures.Count - good.Count;
        StripPane.Visibility = _pictures.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        TogetherButton.IsEnabled = _pictures.Count(p => p is not Page && p.Trouble is null) > 1;
        AllHeading.Header = _pictures.Count > 1 ? $"All {_pictures.Count} pictures" : "All pictures";
        ThisHeading.Header = Current is Page ? "This page" : "This picture";
        string? copies = Current is { } p ? Path.Combine(Path.GetDirectoryName(p.Path)!, Copies.FolderName) : _savedIn;
        FolderButton.Visibility = copies is null ? Visibility.Collapsed : Visibility.Visible;
        if (copies is not null) FolderText.Text = $"{Path.GetFileName(Path.GetDirectoryName(copies))} › {Copies.FolderName}";
        CommandText.Text = Command();
        SaveOne.Visibility = _pictures.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        if (_saving is not null) return;

        SaveOne.IsEnabled = Current is { Trouble: null };
        SaveAll.IsEnabled = good.Count > 0;
        SaveAll.Content = good.Count > 1 ? $"Save {good.Count} copies" : "Save a copy";
        if (_said is not null) { Sum.Text = _said; return; }
        if (_pictures.Count == 0) { Sum.Text = ""; return; }
        List<Picture> made = [.. good.Where(q => q.Made is not null)];
        long before = good.Sum(q => q.Bytes), after = made.Sum(q => q.Made!.Bytes);
        Sum.Text = Count(good.Count, "picture") + $", {Sizes.Text(before)}"
            + (made.Count == 0 ? "" : made.Count == good.Count ? $" → {Sizes.Text(after)}" : $" → {Sizes.Text(after)} so far, {made.Count} of {good.Count} done")
            + (left > 0 ? $". {Count(left, "file")} left out." : "");
    }

    private List<Picture> Good() => [.. _pictures.Where(p => p.Trouble is null)];

    private static string Count(int n, string what) => n == 1 ? $"1 {what}" : $"{n} {what}s";

    /// <summary>A sentence at the foot of the window, until something changes.</summary>
    private void Tell(string text) => Sum.Text = _said = text;

    private string Command() => Current switch
    {
        null => "",
        Page page => $"magick montage {string.Join(' ', page.Members.Select(m => $"\"{m.Name}\""))} -tile {page.Layout.ColumnsFor(page.Members.Count)}x \"{page.Name}\"\n"
            + Recipe.Command(page.Name, Studio.Steps(page, _settings), Target(page)),
        { } p => Recipe.Command(p.Name, Studio.Steps(p, _settings), Target(p)),
    };

    private string Target(Picture p) => Path.Combine(Copies.FolderName, Path.GetFileNameWithoutExtension(p.Name) + _settings.Extension);

    // ---------- saving ----------

    private async void OnSaveAll(object sender, RoutedEventArgs e)
    {
        if (_saving is { } running) running.Cancel();
        else await (_savingNow = Save(Good()));
    }

    private async void OnSaveOne(object sender, RoutedEventArgs e) => await (_savingNow = Save([Current!]));

    private async Task Save(List<Picture> which)
    {
        using var saving = new CancellationTokenSource();
        _saving = saving;
        Working(true);
        await Rest();

        var saved = new List<(Picture Picture, string Copy)>();
        string? fault = null;
        using var lanes = new SemaphoreSlim(Math.Clamp(Environment.ProcessorCount / 4, 1, 4));
        async Task One(Picture p)
        {
            await lanes.WaitAsync(saving.Token);
            try
            {
                Made made = await _studio!.Make(p, _settings, saving.Token);
                string extension = _settings.Extension;
                saved.Add((p, await Task.Run(() => Copies.Put(made.File, p.Path, extension))));
                Sum.Text = $"{saved.Count} of {which.Count} saved";
            }
            catch (MagickException x) { p.Trouble = x.Message; }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { fault = x.Message; }
            finally { lanes.Release(); }
        }
        try { await Task.WhenAll(which.Select(One)); }
        catch (OperationCanceledException) { }

        string text = Count(saved.Count, "copy").Replace("copys", "copies") + " saved";
        // Only the first picture of a file that holds several was copied, so that file stays.
        List<string> originals = [.. saved.Where(s => s.Picture is not Page && s.Picture.Frames == 1 && File.Exists(s.Copy)).Select(s => s.Picture.Path).Where(File.Exists)];
        if (RecycleTick.IsChecked == true && !saving.IsCancellationRequested && originals.Count > 0)
            text += Copies.Recycle(originals, new WindowInteropHelper(this).Handle)
                ? $", and {Count(originals.Count, "original")} put in the Recycle Bin" : ". Windows did not put all the originals in the Recycle Bin";
        RecycleTick.IsChecked = false;
        // An original in the Recycle Bin has nothing more to be done to it here.
        foreach (Picture p in saved.Select(s => s.Picture).Where(p => p is not Page && !File.Exists(p.Path))) Remove(p);
        if (saved.Count > 0) _savedIn = Path.GetDirectoryName(saved[0].Copy);
        if (saving.IsCancellationRequested) text = $"Stopped. {text}{(fault is null ? "" : $". {fault}")}";
        else if (saved.Count < which.Count) text += $". {Count(which.Count - saved.Count, "picture")} not saved{(fault is null ? "" : $": {fault}")}";
        _saving = null;
        Working(false);
        Again();
        Tell(text.TrimEnd('.') + ".");
    }

    private void Working(bool on)
    {
        foreach (UIElement part in new UIElement[] { Adders, Jobs, Strip, SaveOne, RecycleTick }) part.IsEnabled = !on;
        if (on) SaveAll.Content = "Stop";
        else ShowPicture();
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        string copies = Current is { } p ? Path.Combine(Path.GetDirectoryName(p.Path)!, Copies.FolderName) : _savedIn!;
        Open(Directory.Exists(copies) ? copies : Path.GetDirectoryName(copies)!);
    }

    // ---------- the rest ----------

    private void OnCommand(object sender, RoutedEventArgs e)
    {
        bool show = CommandText.Visibility != Visibility.Visible;
        CommandText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        CommandWord.Text = show ? "Hide the command" : "Show the command";
    }

    private void OnImageMagick(object sender, RoutedEventArgs e) => Open("https://imagemagick.org");

    private void OnAbout(object sender, RoutedEventArgs e) => AboutWindow.ShowFor(this, VersionRun.Text);

    private void Open(string what)
    {
        try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true }); }
        catch (Win32Exception x) { Tell($"Windows could not open it. {x.Message}"); }
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
