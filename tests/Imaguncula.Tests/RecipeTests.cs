// Licensed under the Apache License 2.0.
using System.IO;

namespace Imaguncula.Tests;

public class RecipeTests
{
    [Fact]
    public void The_command_turns_crops_shrinks_and_saves_in_that_order()
    {
        var edit = new Edit(1, true, new Crop(0, 0.25, 1, 0.5), false);
        List<string> steps = [.. Recipe.Edited(edit, 2400, 1600), .. Recipe.Saved(Settings.Start)];
        Assert.Equal("magick \"Terrace.jpg\" -auto-orient -colorspace sRGB -rotate 90 -flop -crop 1600x1200+0+600 +repage -resize \"1600x1600>\" "
            + "-background white -alpha remove -alpha off -quality 80 \"Smaller\\Terrace.jpg\"", Recipe.Command("Terrace.jpg", steps, "Smaller\\Terrace.jpg"));
    }

    [Fact]
    public void Leaving_out_the_place_takes_every_note_but_keeps_the_colours() =>
        Assert.Contains("+profile !icc,* +set comment -define png:exclude-chunks=eXIf,tEXt,zTXt,iTXt", string.Join(' ', Recipe.Saved(Settings.Start with { LeaveOutPlace = true })));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_crop_follows_the_picture_when_it_is_turned(bool mirrored)
    {
        Edit start = Edit.None with { Mirror = mirrored, Crop = new Crop(0, 0, 0.25, 0.5) };   // the upper left corner
        Edit right = start.Turned(true);
        Assert.Equal(new Crop(0.5, 0, 0.5, 0.25), right.Crop);                                   // is now the upper right one
        Assert.Equal(mirrored ? 3 : 1, right.Turn);
        Assert.Equal(start, right.Turned(false));
    }

    [Fact]
    public void A_frame_with_a_shape_keeps_it_and_stays_in_the_picture()
    {
        Crop c = Stage.Moved(new Crop(0.5, 0.5, 0.2, 0.1), 0.9, 0, (1, 1), 2);
        Assert.Equal(0.5, c.Width, 6);
        Assert.Equal(0.25, c.Height, 6);
        Assert.Equal((0.5, 0.5), (c.X, c.Y));
    }

    [Fact]
    public void ImageMagicks_file_is_picked_by_its_name_and_only_with_a_fingerprint()
    {
        const string release = """
            {"assets":[
              {"name":"ImageMagick-7.1.2-39-portable-Q16-HDRI-x64.7z","digest":"sha256:aa","browser_download_url":"https://hdri"},
              {"name":"ImageMagick-7.1.2-39-portable-Q16-arm64.7z","digest":"sha256:bb","browser_download_url":"https://arm"},
              {"name":"ImageMagick-7.1.2-39-portable-Q16-x64.7z","digest":"sha256:cc","browser_download_url":"https://right"}]}
            """;
        Assert.Equal(("https://right", "cc"), GetMagick.Pick(release));
        Assert.Throws<InvalidDataException>(() => GetMagick.Pick(release.Replace("sha256:cc", "md5:cc")));
    }
}
