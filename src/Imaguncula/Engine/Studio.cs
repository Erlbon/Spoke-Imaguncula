// Licensed under the Apache License 2.0.
using System.IO;
using System.Globalization;
using System.IO.Compression;
using System.Windows.Media.Imaging;
using System.Xml;

namespace Imaguncula;

/// <summary>Reads pictures and makes their copies with ImageMagick, in a work folder of its own. ImageMagick only ever gets a copy of an
/// original under a plain name, so it cannot change the original and no file name can be read as a command.</summary>
internal sealed class Studio(string magick) : IDisposable
{
    private const string ScreenSize = "1600x1600>";

    private readonly string _work = Directory.CreateTempSubdirectory("Imaguncula-").FullName;
    private int _files;

    public string Magick { get; } = magick;

    public async Task<string> Version()
    {
        string[] words = (await Imaguncula.Magick.Run(Magick, _work, ["-version"], default)).Split(' ', 4);
        return words.Length > 2 ? words[2] : "";
    }

    /// <summary>Reads the picture for the screen, when it has not been read or a page has changed.</summary>
    public async Task Read(Picture p, CancellationToken stop)
    {
        string source = p.Source;
        if (p.Read == source) return;
        string seen = New(".png");
        try
        {
            await Reading(p, async file =>
            {
                string size = await Run(stop, [$"{file}[0]", "-auto-orient", "-colorspace", "sRGB", "-print", "%w %h", "-resize", ScreenSize, "-define", "png:compression-level=1", seen]);
                int frames = int.Parse((await Run(stop, ["identify", "-ping", "-format", "%n\n", file])).Split('\n')[0], CultureInfo.InvariantCulture);
                (int w, int h) = Pair(size);
                p.SetRead(source, Load(seen), w, h, frames);
            }, stop);
        }
        finally { Drop(In(seen)); }
    }

    /// <summary>Makes the copy, or gives back the one made before with the same settings.</summary>
    public async Task<Made> Make(Picture p, Settings settings, CancellationToken stop)
    {
        await Read(p, stop);
        List<string> steps = Steps(p, settings);
        string key = $"{p.Read} {string.Join(' ', steps)} {settings.Extension}";
        if (p.Made?.Key == key) return p.Made;
        Made? made = null;
        string copy = New(settings.Extension);
        try
        {
            await Reading(p, async file =>
            {
                (int w, int h) = Pair(await Run(stop, [$"{file}[0]", .. steps, "-print", "%w %h", copy]));
                made = new Made(key, In(copy), new FileInfo(In(copy)).Length, w, h);
            }, stop);
        }
        finally { if (made is null) Drop(In(copy)); }
        if (p.Made is { } old) Drop(old.File);
        return p.Made = made!;
    }

    public static List<string> Steps(Picture p, Settings settings) => [.. Recipe.Edited(p.Edit, p.Width, p.Height), .. Recipe.Saved(settings)];

    /// <summary>The finished copy at screen size. ImageMagick reads it back, since Windows does not know every type.</summary>
    public async Task<BitmapSource> See(Made made, CancellationToken stop)
    {
        string seen = New(".png");
        try
        {
            await Run(stop, [Path.GetFileName(made.File), "-resize", ScreenSize, "-define", "png:compression-level=1", seen]);
            return Load(seen);
        }
        finally { Drop(In(seen)); }
    }

    /// <summary>Gives <paramref name="use"/> the name of a file in the work folder: the copied original, or the page put together. A drawing is cleaned first.</summary>
    private async Task Reading(Picture p, Func<string, Task> use, CancellationToken stop)
    {
        if (p is Page page)
        {
            if (page.Built?.Source != page.Source)
            {
                string built = New(".png"), source = page.Source;
                await PutTogether(page, built, stop);
                if (page.Built is { } old) Drop(In(old.File));
                page.Built = (source, built);
            }
            await use(page.Built!.Value.File);
            return;
        }

        string extension = Path.GetExtension(p.Path);
        string file = New(extension.Skip(1).All(char.IsAsciiLetterOrDigit) ? extension.ToLowerInvariant() : "");
        try
        {
            if (!Drawing.Is(Path.GetExtension(file)))
            {
                await Task.Run(() => File.Copy(p.Path, In(file)), stop);
                await use(file);
                return;
            }
            await Task.Run(() =>
            {
                using FileStream original = File.OpenRead(p.Path);
                using Stream plain = extension.EndsWith('z') || extension.EndsWith('Z') ? new GZipStream(original, CompressionMode.Decompress) : original;
                Drawing.Clean(plain, In(file));
            }, stop);
            // Asked for by name, since ImageMagick otherwise tries another program first, and our rules stop it there.
            await use($"rsvg:{file}");
        }
        catch (Exception e) when (e is XmlException or InvalidDataException) { throw new MagickException("The drawing is damaged, or it is not an SVG drawing."); }
        catch (MagickException e) { throw new MagickException(Reasons.For(extension, e.Message)); }
        finally
        {
            Drop(In(file));
        }
    }

    private async Task PutTogether(Page page, string to, CancellationToken stop)
    {
        var cells = new List<string>();
        try
        {
            int columns = page.Layout.ColumnsFor(page.Members.Count), side = Math.Clamp(6000 / columns, 200, 1600), gap = side / 60 + 4;
            foreach (Picture p in page.Members)
            {
                await Read(p, stop);
                string cell = New(".png");
                cells.Add(cell);
                await Reading(p, file => Run(stop, [$"{file}[0]", .. Recipe.Edited(p.Edit, p.Width, p.Height), "-resize", $"{side}x{side}>", cell]), stop);
            }
            string ground = page.Layout.Black ? "black" : "white";
            await Run(stop, ["montage", .. cells, "-background", ground, "-tile", $"{columns}x", "-geometry", $"{side}x{side}>+{gap}+{gap}", "-depth", "8", to]);
            if (page.Layout.Shape == PageShape.AsNeeded) return;
            // A4 at 300 dots to the inch
            string a4 = page.Layout.Shape == PageShape.Upright ? "2480x3508" : "3508x2480";
            await Run(stop, [to, "-resize", a4, "-background", ground, "-gravity", "center", "-extent", a4, to]);
        }
        finally { foreach (string cell in cells) Drop(In(cell)); }
    }

    private Task<string> Run(CancellationToken stop, IEnumerable<string> arguments) => Imaguncula.Magick.Run(Magick, _work, arguments, stop);

    private string New(string extension) => $"p{Interlocked.Increment(ref _files)}{extension}";

    private string In(string file) => Path.Combine(_work, file);

    private static void Drop(string file)
    {
        try
        {
            if (!File.Exists(file)) return;
            File.SetAttributes(file, FileAttributes.Normal);   // a read-only original gives a read-only copy
            File.Delete(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // still held for a moment (seen after Stop); it goes with the work folder
    }

    private static (int, int) Pair(string text)
    {
        string[] n = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return (int.Parse(n[0], CultureInfo.InvariantCulture), int.Parse(n[1], CultureInfo.InvariantCulture));
    }

    private BitmapSource Load(string file)
    {
        using FileStream s = File.OpenRead(In(file));
        BitmapFrame b = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        b.Freeze();
        return b;
    }

    public void Dispose()
    {
        try { Directory.Delete(_work, true); }
        catch (IOException) { }   // an ImageMagick that is just ending still holds a file; Windows clears its temp folder later
        catch (UnauthorizedAccessException) { }
    }
}
