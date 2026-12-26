// Licensed under the Apache License 2.0.
using System.IO;

namespace Imaguncula.Tests;

public sealed class GetRuntimeTests
{
    [Fact]
    public void Only_an_unchanged_file_from_Microsoft_may_start()
    {
        // Any file with Microsoft's signature in it will do; this one comes with the test tools.
        string signed = Path.Combine(AppContext.BaseDirectory, "Microsoft.TestPlatform.CoreUtilities.dll"), changed = Path.GetTempFileName();
        try
        {
            Assert.True(GetRuntime.IsMicrosofts(signed));
            byte[] bytes = File.ReadAllBytes(signed);
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(changed, bytes);
            Assert.False(GetRuntime.IsMicrosofts(changed));
            Assert.False(GetRuntime.IsMicrosofts(typeof(GetRuntime).Assembly.Location));
        }
        finally { File.Delete(changed); }
    }
}
