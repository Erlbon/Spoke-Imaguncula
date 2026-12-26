// Licensed under the Apache License 2.0.
namespace Effingo;

/// <summary>Which files Effingo looks for in a folder, and why one is left out, in words for the user.</summary>
internal static class Reasons
{
    /// <summary>Endings of picture files ImageMagick reads by itself. A folder is searched for these; a file the user adds by hand is always tried.</summary>
    public static readonly HashSet<string> PictureEndings = new((
        "jpg jpeg jpe jfif png gif webp heic heif avif avci tif tiff bmp dib ico cur svg svgz psd psb xcf jxl jp2 j2k j2c jpc jpf jpm jpx qoi tga icb vda vst dds exr hdr hdri rgbe " +
        "3fr arw cr2 cr3 crw dcr dng erf iiq k25 kdc mdc mef mos mrw nef nrw orf pef raf raw rw2 rwl sr2 srf srw x3f " +
        "emf wmf pcx dcx pcd pct pict pict1 pict2 pbm pgm ppm pnm pam pfm phm ras sun sgi rgbf rla rle xbm xpm xwd wbmp wpg miff mpc fits fts dcm dicom dcm30 dpx cin djvu djv jbg jbig jng mng fpx palm pdb sixel six " +
        "tim tm2 vicar viff vips otb hrz mtv pix aai art avs cut fax g3 g4 farbfeld ff ftxt ipl pwp sct sfw pgx uhdr ase aseprite").Split(' ').Select(e => "." + e), StringComparer.OrdinalIgnoreCase);

    private static readonly (string Endings, string Program)[] NeedAnother =
    [
        ("pdf pdfa epdf ai ps eps epi epsf epsi pcl xps", "Ghostscript"),
        ("doc docx xls xlsx ppt pptx odt odg vsd vsdx epub", "LibreOffice"),
        ("mp4 m4v mov mkv avi webm wmv mpg mpeg m2v flv 3gp 3g2", "ffmpeg"),
        ("htm html shtml", "html2ps"),
        ("dot gv", "Graphviz"),
        ("jxr wdp hdp bpg lep sid dvi blend hpg hpgl ilbm iff", "a converter"),
    ];

    public static string For(string extension, string magickSaid)
    {
        string ending = extension.TrimStart('.').ToLowerInvariant();
        foreach ((string endings, string program) in NeedAnother)
            if (endings.Split(' ').Contains(ending))
                return $"ImageMagick needs another program ({program}) to read .{ending} files, and Effingo does not start it.";
        if (ending is "msl" or "mvg" or "msvg") return $"A .{ending} file is a script for ImageMagick, not a picture. Effingo does not run scripts.";
        if (magickSaid.StartsWith("It took", StringComparison.Ordinal)) return magickSaid;
        if (magickSaid.Contains("limit", StringComparison.OrdinalIgnoreCase) || magickSaid.Contains("resources exhausted", StringComparison.OrdinalIgnoreCase))
            return "The picture is larger than Effingo allows: 64,000 pixels on a side, or two minutes of work.";
        return magickSaid.Contains("no decode delegate", StringComparison.OrdinalIgnoreCase) ? "ImageMagick does not know this type of file." : "ImageMagick could not read the file. It may be damaged.";
    }
}
