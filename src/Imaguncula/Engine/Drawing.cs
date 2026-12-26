// Licensed under the Apache License 2.0.
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Imaguncula;

/// <summary>SVG drawings. One can name other files, also on another PC, and ImageMagick 7.1.2-39 fetches them whatever its rules say. So a
/// drawing from a stranger could put a picture from this PC in the copy. Everything that points out of the drawing is taken out first.</summary>
internal static partial class Drawing
{
    public static bool Is(string extension) => extension is ".svg" or ".svgz";

    [GeneratedRegex(@"@import[^;]*;?|url\(\s*[""']?(?!\s*[""']?(#|data:image/(png|jpe?g|gif|webp)[;,]))[^)]*\)?", RegexOptions.IgnoreCase)]
    private static partial Regex Outside();

    [GeneratedRegex(@"^(#|data:image/(png|jpe?g|gif|webp)[;,])", RegexOptions.IgnoreCase)]
    private static partial Regex Inside();

    /// <exception cref="XmlException">It is not a drawing, or it is damaged.</exception>
    public static void Clean(Stream from, string to)
    {
        // Without a resolver no outside entity is read, and the cap stops a small file that unfolds to gigabytes.
        using var reader = XmlReader.Create(from, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = null, MaxCharactersFromEntities = 10_000_000 });
        XDocument drawing = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        drawing.DocumentType?.Remove();
        drawing.DescendantNodes().OfType<XProcessingInstruction>().Remove();
        drawing.Descendants().Where(e => e.Name.NamespaceName.Contains("XInclude", StringComparison.OrdinalIgnoreCase)).Remove();
        drawing.Descendants().Attributes().Where(a => a.Name.LocalName == "href" && !Inside().IsMatch(a.Value)).Remove();
        foreach (XAttribute a in drawing.Descendants().Attributes().Where(a => !a.IsNamespaceDeclaration && a.Name.LocalName != "href")) a.Value = Style(a.Value);
        foreach (XElement e in drawing.Descendants().Where(e => e.Name.LocalName == "style")) e.Value = Style(e.Value);
        drawing.Save(to);
    }

    private static string Style(string text)
    {
        if (!text.Contains("url", StringComparison.OrdinalIgnoreCase) && !text.Contains('@') && !text.Contains('\\')) return text;
        text = text.Replace("\\", "");   // CSS can spell url( with these
        for (string before = ""; before != text;) text = Outside().Replace(before = text, "none");
        return text;
    }
}
