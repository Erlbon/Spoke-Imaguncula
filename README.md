# Spoke-Imaguncula

Spoke-Imaguncula makes copies of your pictures: smaller, as another type, cropped, turned, in better light, or several on one page.
You see before and after side by side, and you can do one picture or a whole folder. It is made for
[Roda](https://github.com/Erlbon/Roda), a desktop for Windows, but it also works alone.

[ImageMagick](https://imagemagick.org), a program of its own by ImageMagick Studio LLC, does the work on the pictures. Imaguncula is the
window in front of it. Imaguncula is not made or approved by ImageMagick Studio.

*Imaguncula* is Latin for "a little picture".

This is an early version.

## What it does

- **Make smaller:** pick E-mail, Web or a size of your own, and how fine the picture must be. It never makes a picture larger.
- **Save as** JPEG, PNG, WebP or AVIF.
- **Crop** to a free shape, a square, 4:3 or 16:9.
- **Turn** and **mirror**. Pictures that the camera saved sideways come up the right way.
- **Better light** for dark or pale pictures, with one button.
- **Put together** several pictures on one page, also on A4.
- **Leave out where it was taken**, with a tick. The date and the camera are then left out too.

## Your originals

Imaguncula never changes an original. The copies go in a folder called **Smaller** beside the originals, with the same names. When a name
is taken, the copy gets a number.

The tick **Put the originals in the Recycle Bin** is off each time you start Imaguncula. An original goes there only when its copy is saved.

## Which files it opens

Every picture type that ImageMagick reads by itself, such as JPEG, PNG, GIF, WebP, HEIC, AVIF, TIFF, BMP, Photoshop, SVG and the raw
files of cameras. From a file that holds several pictures, Imaguncula takes the first.

[Files that do not open](docs/FILES.md) has the list of the others, and why.

## What you need

- 64-bit Windows 10 or 11
- ImageMagick. If it is missing, press **Get ImageMagick** in Imaguncula.
- Microsoft's Visual C++ runtime, which ImageMagick needs. Many PCs have it. If it is missing, press **Get it from Microsoft**.

These two buttons are the only times Imaguncula goes online.

The smaller file of a release, `Spoke-Imaguncula-<version>-win-x64-net10.zip`, is for Roda, which has .NET 10 for it. The other one has
.NET in it.

[For developers](docs/DEVELOPING.md)
