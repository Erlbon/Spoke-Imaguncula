// Licensed under the Apache License 2.0.
using System.IO;
using System.Text;

namespace Imaguncula.Tests;

public class DrawingTests
{
    [Fact]
    public void Nothing_in_a_drawing_can_point_out_of_it()
    {
        const string drawing = """
            <?xml-stylesheet href="file:///C:/SECRET1.css"?>
            <!DOCTYPE svg [<!ENTITY s SYSTEM "file:///C:/SECRET2.txt">]>
            <svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" xmlns:xi="http://www.w3.org/2001/XInclude">
              <style>@import "SECRET3.css"; @im@import x;port url(SECRET4.css); a { fill: u\rl('SECRET5.svg#a') } b { fill: url(#sun) }</style>
              <image xlink:href="file:///C:/SECRET6.png"/><image href="\\server\SECRET7.png"/><xi:include href="SECRET8.svg"/>
              <rect filter="url( &quot;SECRET9.svg#f&quot; )" fill="url(#sun)" style="fill:url(//server/SECRET10)"/>
              <text>&s;Cairo</text><use xlink:href="#sun"/><image xlink:href="data:image/png;base64,AAAA"/><image xlink:href="data:image/svg+xml,SECRET11"/>
            </svg>
            """;
        string file = Path.GetTempFileName();
        try
        {
            Drawing.Clean(new MemoryStream(Encoding.UTF8.GetBytes(drawing)), file);
            string clean = File.ReadAllText(file);
            Assert.DoesNotContain("SECRET", clean);
            Assert.DoesNotContain("@import", clean);
            foreach (string kept in new[] { "Cairo", "fill=\"url(#sun)\"", "fill: url(#sun)", "xlink:href=\"#sun\"", "data:image/png;base64,AAAA" }) Assert.Contains(kept, clean);
        }
        finally { File.Delete(file); }
    }
}
