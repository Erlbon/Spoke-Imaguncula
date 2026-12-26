# Files that do not open

Back to the [README](../README.md).

Imaguncula opens every picture type that ImageMagick reads by itself. These do not open, by the rules in `src/Imaguncula/Rules/policy.xml`:

| What | Why |
|---|---|
| PDF, AI, EPS, PostScript, PCL, XPS | ImageMagick gives them to Ghostscript or a program like it. Imaguncula starts no other programs. |
| Word, Excel, PowerPoint, OpenDocument, Visio, EPUB | ImageMagick gives them to LibreOffice. |
| Video (MP4, MOV, MKV, AVI, WebM and others) | ImageMagick gives it to ffmpeg. |
| Web pages, DVI, Graphviz drawings, HP-GL plots, Blender files | Each needs a program of its own. |
| JPEG XR (JXR, WDP), BPG, Lepton (LEP), MrSID (SID), ILBM | Rare picture types that ImageMagick only reads with a converter beside it. |
| MSL, MVG and MSVG | Script files for ImageMagick, not pictures. |
| Web addresses, the clipboard and the screen | Not files. |

A picture is also refused when it is over 64,000 pixels on a side, or when the work takes more than two minutes. An SVG drawing opens,
but Imaguncula first takes out everything in it that points to other files or web pages.

A folder is searched for the endings of picture files (`Reasons.cs`). A file with another ending is always tried when you add it by hand.

The list comes from the source of ImageMagick 7.1.2-39 (`config/delegates.xml.in` and `coders`). What the Windows program says it can read
(`magick -list format`) agrees with it, except that the Windows program cannot read DjVu, JBIG and FlashPix.
