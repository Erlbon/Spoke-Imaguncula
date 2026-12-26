New in 0.1.0.2: the window fits on small screens. Before, its top edge could be outside the screen.

Imaguncula makes copies of your pictures: smaller, as JPEG, PNG, WebP or AVIF, cropped, turned, in better light, or several on one page. You see before and after side by side. It never changes an original.

## Install

1. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64). You need 64-bit Windows 10 or 11.
2. Download `Spoke-Imaguncula-0.1.0.2-win-x64.zip`, and unpack it.
3. Double-click `Imaguncula.exe`.
4. Press **Get ImageMagick**. ImageMagick does the work on the pictures. Imaguncula downloads it (12 MB) from ImageMagick's own releases and checks it. If your Windows cannot unpack the file, install ImageMagick from [its own page](https://imagemagick.org/script/download.php#windows).

## Things to know

- This is an early version. iPhone pictures (HEIC) and the raw files of cameras are not tested yet.
- **Leave out where it was taken** is off until you tick it. Without it, a copy keeps the place, the date and the camera.
- PDF, PostScript, Office files and video do not open. [Files that do not open](https://github.com/Erlbon/Spoke-Imaguncula/blob/main/docs/FILES.md) tells why.
- The files are not signed, so Windows can show a warning the first time. `SHA256SUMS` holds the checksum.
