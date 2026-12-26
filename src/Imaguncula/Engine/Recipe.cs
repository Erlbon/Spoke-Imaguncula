// Licensed under the Apache License 2.0.
namespace Imaguncula;

internal enum SaveType { Jpeg, Png, WebP, Avif }

/// <summary>What goes for all the pictures. Longest is the longest side in pixels, 0 for full size.</summary>
internal sealed record Settings(int Longest, int Quality, SaveType Type, bool LeaveOutPlace)
{
    public static readonly Settings Start = new(1600, 80, SaveType.Jpeg, false);

    public string Extension => Type switch { SaveType.Jpeg => ".jpg", SaveType.Png => ".png", SaveType.WebP => ".webp", _ => ".avif" };
}

/// <summary>What stays after a crop, as shares (0 to 1) of the turned and mirrored picture.</summary>
internal sealed record Crop(double X, double Y, double Width, double Height);

/// <summary>What goes for one picture: quarter turns to the right, then the mirror, then the crop.</summary>
internal sealed record Edit(int Turn, bool Mirror, Crop? Crop, bool BetterLight)
{
    public static readonly Edit None = new(0, false, null, false);

    /// <summary>A quarter turn of the picture as it is shown now. In a mirrored picture the turn beneath the mirror goes the other way.</summary>
    public Edit Turned(bool right) => this with
    {
        Turn = (Turn + (right != Mirror ? 1 : 3)) % 4,
        Crop = Crop is not { } c ? null : right ? new Crop(1 - c.Y - c.Height, c.X, c.Height, c.Width) : new Crop(c.Y, 1 - c.X - c.Width, c.Height, c.Width),
    };

    public Edit Mirrored() => this with { Mirror = !Mirror, Crop = Crop is { } c ? c with { X = 1 - c.X - c.Width } : null };
}

/// <summary>The arguments ImageMagick gets, without the file names.</summary>
internal static class Recipe
{
    // Half of what auto-gamma would do: all of it turns a night sky into day. It works on a clone without see-through parts, since
    // both steps would make those solid; the last line puts them back.
    private static readonly string[] BetterLight =
    [
        "-alpha", "set", "(", "+clone", "-alpha", "off", "-contrast-stretch", "0.1%x0.1%",
        "(", "+clone", "-auto-gamma", ")", "-define", "compose:args=50", "-compose", "blend", "-composite", ")",
        "+swap", "-compose", "CopyAlpha", "-composite",
    ];

    /// <summary>The camera's own turn first, then the edit.</summary>
    public static List<string> Edited(Edit edit, int width, int height)
    {
        List<string> a = ["-auto-orient", "-colorspace", "sRGB"];
        if (edit.Turn != 0) a.AddRange(["-rotate", $"{edit.Turn * 90}"]);
        if (edit.Mirror) a.Add("-flop");
        if (edit.Crop is { } c)
        {
            (int w, int h) = edit.Turn % 2 == 0 ? (width, height) : (height, width);
            int cw = Math.Max(1, (int)Math.Round(c.Width * w)), ch = Math.Max(1, (int)Math.Round(c.Height * h));
            a.AddRange(["-crop", $"{cw}x{ch}+{Math.Min((int)Math.Round(c.X * w), w - cw)}+{Math.Min((int)Math.Round(c.Y * h), h - ch)}", "+repage"]);
        }
        if (edit.BetterLight) a.AddRange(BetterLight);
        return a;
    }

    public static List<string> Saved(Settings s)
    {
        List<string> a = [];
        if (s.Longest > 0) a.AddRange(["-resize", $"{s.Longest}x{s.Longest}>"]);
        // JPEG has no see-through parts; without this they turn black.
        if (s.Type == SaveType.Jpeg) a.AddRange(["-background", "white", "-alpha", "remove", "-alpha", "off"]);
        // ImageMagick cannot take out the place alone, so every note goes. The colour profile stays, or the colours would change.
        if (s.LeaveOutPlace) a.AddRange(["+profile", "!icc,*", "+set", "comment", "-define", "png:exclude-chunks=eXIf,tEXt,zTXt,iTXt"]);
        if (s.Type != SaveType.Png) a.AddRange(["-quality", $"{s.Quality}"]);
        return a;
    }

    /// <summary>The whole command as a person would type it.</summary>
    public static string Command(string input, IEnumerable<string> steps, string output) =>
        string.Join(' ', new[] { "magick", $"\"{input}\"" }.Concat(steps.Select(s => s.Any(c => " >!%*,()".Contains(c)) ? $"\"{s}\"" : s)).Append($"\"{output}\""));
}
