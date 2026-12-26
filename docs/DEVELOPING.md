# Spoke-Effingo for developers

Back to the [README](../README.md).

## Build

You need 64-bit Windows 10 or 11 and the .NET 10 SDK.

```powershell
dotnet build src/Effingo/Effingo.csproj
dotnet test tests/Effingo.Tests/Effingo.Tests.csproj
```

## How it works

- **ImageMagick** (`Engine/Magick.cs`) is looked for in the Roda folder, where its own setup put it, on the PATH, and last beside Effingo.
  Every job is a process of its own, with less priority, and it is stopped after 150 seconds.
- **The rules** (`Rules/policy.xml`) are given to it with `MAGICK_CONFIGURE_PATH`. ImageMagick allows everything that they do not deny.
- **The originals:** ImageMagick only gets a copy under a plain name (`p12.jpg`) in a work folder. It cannot change the original, and no
  file name can be read as a command.
- **The command** (`Engine/Recipe.cs`) is what the window shows under "Show the command", with the real names.
- **Copies are made in the background** (`Engine/Studio.cs`), the picture on the screen first. Save puts the finished ones in their folder
  (`Engine/Copies.cs`).
- **A page** ("Put together") is a picture like the others in the strip, made with `montage`.
- **The look** is Roda's: Metal Light for its light themes, Dark for the others.

## Not checked yet

Nobody has run Effingo with ImageMagick itself. Check this first:

1. `magick -list policy` shows our rules, and they win over the ones that come with the portable file.
2. Windows' `tar` unpacks ImageMagick's own `.7z`.
3. A real iPhone picture (HEIC), one from a 48-megapixel camera, and a camera's raw file open.
4. A picture with a place in it has none after the tick, in all four types. Look with `magick identify -verbose`.
5. Better light looks right on dark and on pale pictures.
6. `magick montage` works without a font set up.
