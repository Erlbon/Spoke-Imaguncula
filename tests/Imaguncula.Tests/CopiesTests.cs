// Licensed under the Apache License 2.0.
using System.IO;

namespace Imaguncula.Tests;

public sealed class CopiesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("Imaguncula-test-").FullName;

    [Fact]
    public void A_taken_name_gets_a_number_and_nothing_is_written_over()
    {
        string original = Path.Combine(_folder, "Ferry.heic"), made = Path.Combine(_folder, "made.tmp");
        File.WriteAllText(original, "original");
        File.WriteAllText(made, "copy 1");
        string first = Copies.Put(made, original, ".jpg");
        File.WriteAllText(made, "copy 2");
        string second = Copies.Put(made, original, ".jpg");

        Assert.Equal(Path.Combine(_folder, "Smaller", "Ferry.jpg"), first);
        Assert.Equal(Path.Combine(_folder, "Smaller", "Ferry (2).jpg"), second);
        Assert.Equal(("original", "copy 1", "copy 2"), (File.ReadAllText(original), File.ReadAllText(first), File.ReadAllText(second)));
    }

    public void Dispose() => Directory.Delete(_folder, true);
}
