# Spoke-Imaguncula for developers

Back to the [README](../README.md).

## Build

You need 64-bit Windows 10 or 11 and the .NET 10 SDK.

```powershell
git submodule update --init   # Roda-Look, the box Roda and its Spokes share
dotnet build src/Imaguncula/Imaguncula.csproj
dotnet test tests/Imaguncula.Tests/Imaguncula.Tests.csproj
```

## How it works

- **ImageMagick** (`Engine/Magick.cs`) is looked for in the Roda folder, where its own setup put it, on the PATH, and last beside Imaguncula.
  Every job is a process of its own, with less priority, and it is stopped after 150 seconds.
- **Microsoft's Visual C++ runtime** (`Engine/GetRuntime.cs`): ImageMagick's portable file needs `VCOMP140.dll`, which a new Windows does
  not have. Its program then ends with 0xC0000135, and the window offers Microsoft's own setup. It starts only with Microsoft's signature.
- **.NET:** `pack.ps1` makes one zip with .NET in it and a small one, which uses the .NET in `..\DotNet` (Roda's) or the one in Windows.
- **The rules** (`Rules/policy.xml`) are given to it with `MAGICK_CONFIGURE_PATH`. ImageMagick allows everything that they do not deny.
- **The originals:** ImageMagick only gets a copy under a plain name (`p12.jpg`) in a work folder. It cannot change the original, and no
  file name can be read as a command.
- **The command** (`Engine/Recipe.cs`) is what the window shows under "Show the command", with the real names.
- **Copies are made in the background** (`Engine/Studio.cs`), the picture on the screen first. Save puts the finished ones in their folder
  (`Engine/Copies.cs`).
- **A page** ("Put together") is a picture like the others in the strip, made with `montage`.
- **The look** is Roda's: Metal Light for its light themes, Dark for the others.

- **SVG drawings** are cleaned first (`Engine/Drawing.cs`). ImageMagick 7.1.2-39 fetches the files a drawing names, on this PC and on
  others, also with its own rule `svg: external-references` set to none.

## What was checked, and what was not

Checked on 26 Dec 2026 with ImageMagick 7.1.2-39 (portable, Q16, x64):

- Our rules win over the ones in the portable file, and Windows' `tar` unpacks its `.7z`.
- About 40 types of picture that ImageMagick can also write were made and read back.
- The place, the date and the camera are gone from JPEG, PNG, WebP and AVIF with the tick, and kept without it.
- PDF and PostScript are refused, also under the name of a picture.
- Pictures of 48 and 200 megapixels open and get their copies.
- "Get ImageMagick" fetches the file, checks it and unpacks it.

Not checked: a real iPhone picture (HEIC) and a camera's raw file. ImageMagick can read them but not make them.
