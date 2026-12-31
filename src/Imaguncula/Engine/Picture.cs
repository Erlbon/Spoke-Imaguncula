// Licensed under the Apache License 2.0.
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Imaguncula;

/// <summary>A finished copy, still in Imaguncula's own work folder.</summary>
internal sealed record Made(string Key, string File, long Bytes, int Width, int Height);

/// <summary>One picture in the strip, with the edit that goes for it alone.</summary>
internal class Picture(string path) : INotifyPropertyChanged
{
    private Edit _edit = Edit.None;
    private BitmapSource? _before;
    private Made? _made;
    private string? _trouble;

    /// <summary>The original. For a page it is only the name and the folder that its copy gets.</summary>
    public string Path { get; } = path;
    public string Name => System.IO.Path.GetFileName(Path);

    /// <summary>The size the camera's own turn gives it.</summary>
    public int Width { get; private set; }
    public int Height { get; private set; }

    /// <summary>How many pictures the file holds (a moving GIF, a scanned document). Only the first is used.</summary>
    public int Frames { get; private set; } = 1;
    public virtual long Bytes { get; } = System.IO.File.Exists(path) ? new FileInfo(path).Length : 0;

    /// <summary>What the picture was read with; a page is read again when this changes.</summary>
    public virtual string Source => "";
    public string? Read { get; private set; }

    public Edit Edit { get => _edit; set { _edit = value; Changed(nameof(Thumb)); } }

    /// <summary>The picture as it was, at screen size.</summary>
    public BitmapSource? Before => _before;

    public Made? Made { get => _made; set { _made = value; Changed(nameof(Said)); } }

    /// <summary>Why it cannot be read or made, for the user. Null when it can.</summary>
    public string? Trouble { get => _trouble; set { _trouble = value; Changed(); Changed(nameof(Said)); } }

    public string Said => Trouble is not null ? Roda.Common.RodaLanguage.Text("Left out") : Made is null ? Sizes.Text(Bytes) : $"{Sizes.Text(Bytes)} → {Sizes.Text(Made.Bytes)}";

    public BitmapSource? Thumb
    {
        get
        {
            if (_before is null) return null;
            double k = Math.Min(1, 220.0 / Math.Max(_before.PixelWidth, _before.PixelHeight));
            var small = new TransformedBitmap(_before, new ScaleTransform(k, k));
            return Shown(small, _edit, true);
        }
    }

    public void SetRead(string source, BitmapSource before, int width, int height, int frames)
    {
        (Read, _before, Width, Height, Frames) = (source, before, width, height, frames);
        Trouble = null;
        Changed(nameof(Thumb));
    }

    /// <summary>A bitmap with the edit's turn, mirror and crop, as ImageMagick does them.</summary>
    public static BitmapSource Shown(BitmapSource from, Edit edit, bool cropped)
    {
        var how = new TransformGroup { Children = { new RotateTransform(edit.Turn * 90), new ScaleTransform(edit.Mirror ? -1 : 1, 1) } };
        BitmapSource b = new TransformedBitmap(from, how);
        if (cropped && edit.Crop is { } c)
        {
            int x = (int)(c.X * b.PixelWidth), y = (int)(c.Y * b.PixelHeight);
            b = new CroppedBitmap(b, new Int32Rect(x, y, Math.Clamp((int)Math.Round(c.Width * b.PixelWidth), 1, b.PixelWidth - x), Math.Clamp((int)Math.Round(c.Height * b.PixelHeight), 1, b.PixelHeight - y)));
        }
        b.Freeze();
        return b;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

internal enum PageShape { AsNeeded, Upright, Sideways }

/// <summary>How a page is put together. Columns is 0 for as many as fits best.</summary>
internal sealed record Layout(int Columns, PageShape Shape, bool Black)
{
    public int ColumnsFor(int pictures) => Columns > 0 ? Columns : (int)Math.Ceiling(Math.Sqrt(pictures));
}

/// <summary>Several pictures on one page. It is a picture like the others: it can be made smaller, cropped and saved.</summary>
internal sealed class Page(IReadOnlyList<Picture> members, string path) : Picture(path)
{
    public IReadOnlyList<Picture> Members { get; } = members;
    public Layout Layout { get; set; } = new(0, PageShape.AsNeeded, false);

    /// <summary>The page as it was last put together, in the work folder, and what it was made from.</summary>
    public (string Source, string File)? Built { get; set; }
    public override long Bytes => 0;
    public override string Source => $"{Layout}|{string.Join('|', Members.Select(m => $"{m.Path}{m.Edit}"))}";
}

internal static class Sizes
{
    public static string Text(long bytes) => bytes switch
    {
        0 => "",
        >= 1 << 20 => $"{bytes / 1048576.0:0.0} MB",
        _ => $"{Math.Max(1, bytes / 1024)} KB",
    };
}
