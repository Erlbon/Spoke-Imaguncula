# Spoke-Effingo

Spoke-Effingo makes copies of your pictures: smaller, as another type, cropped, turned, in better light, or several on one page.
You see before and after side by side, and you can do one picture or a whole folder. It is made for
[Roda](https://github.com/Erlbon/Roda), a desktop for Windows, but it also works alone.

[ImageMagick](https://imagemagick.org), a program of its own by ImageMagick Studio LLC, does the work on the pictures. Effingo is the
window in front of it. Effingo is not made or approved by ImageMagick Studio.

*Effingo* is Latin for "I form, I portray".

**There is no release yet.** This is an early version, and it has not been tried with ImageMagick itself.

## What it does

- **Make smaller:** pick E-mail, Web or a size of your own, and how fine the picture must be. It never makes a picture larger.
- **Save as** JPEG, PNG, WebP or AVIF.
- **Crop** to a free shape, a square, 4:3 or 16:9.
- **Turn** and **mirror**. Pictures that the camera saved sideways come up the right way.
- **Better light** for dark or pale pictures, with one button.
- **Put together** several pictures on one page, also on A4.
- **Leave out where it was taken**, with a tick. The date and the camera are then left out too.

## Your originals

Effingo never changes an original. The copies go in a folder called **Smaller** beside the originals, with the same names. When a name
is taken, the copy gets a number.

The tick **Put the originals in the Recycle Bin** is off each time you start Effingo. An original goes there only when its copy is saved.

## Which files it opens

Every picture type that ImageMagick reads by itself, such as JPEG, PNG, GIF, WebP, HEIC, AVIF, TIFF, BMP, Photoshop, SVG and the raw
files of cameras. From a file that holds several pictures, Effingo takes the first.

[Files that do not open](docs/FILES.md) has the list of the others, and why.

## What you need

- 64-bit Windows 10 or 11
- The [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- ImageMagick. If it is missing, press **Get ImageMagick** in Effingo. That is the only time Effingo goes online.

[For developers](docs/DEVELOPING.md)
