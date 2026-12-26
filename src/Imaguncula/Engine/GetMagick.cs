// Licensed under the Apache License 2.0.
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Imaguncula;

/// <summary>Gets ImageMagick's own portable file from its newest release, when the user presses the button. Only this and GetRuntime go online.</summary>
internal static partial class GetMagick
{
    private const string Newest = "https://api.github.com/repos/ImageMagick/ImageMagick/releases/latest";

    [GeneratedRegex(@"^ImageMagick-[\d.-]+-portable-Q16-x64\.7z$")]
    private static partial Regex Wanted();

    public static async Task Run(IProgress<double> progress, CancellationToken stop)
    {
        using var web = new HttpClient();
        web.DefaultRequestHeaders.UserAgent.ParseAdd("Imaguncula");
        (string address, string sha256) = Pick(await web.GetStringAsync(Newest, stop));

        string fresh = Magick.OwnFolder + ".new", file = fresh + ".7z";
        try
        {
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
            await Download(web, address, file, progress, stop);
            await using (FileStream got = File.OpenRead(file))
                if (!Convert.ToHexString(await SHA256.HashDataAsync(got, stop)).Equals(sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The file is not the one ImageMagick put out. Imaguncula threw it away.");

            // Windows' own tar reads .7z. It loses letters outside the PC's code page in a path it is given, so it works in the folder.
            Directory.CreateDirectory(fresh);
            using Process tar = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "tar.exe"), ["-xf", Path.Combine("..", Path.GetFileName(file))]) { WorkingDirectory = fresh, CreateNoWindow = true })!;
            await tar.WaitForExitAsync(stop);
            string? program = Directory.EnumerateFiles(fresh, "magick.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (tar.ExitCode != 0 || program is null) throw new InvalidDataException("Windows could not unpack ImageMagick's file.");
            if (Directory.Exists(Magick.OwnFolder)) Directory.Delete(Magick.OwnFolder, true);
            Directory.Move(Path.GetDirectoryName(program)!, Magick.OwnFolder);
        }
        finally
        {
            File.Delete(file);
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
        }
    }

    internal static async Task Download(HttpClient web, string address, string file, IProgress<double> progress, CancellationToken stop)
    {
        using HttpResponseMessage answer = await web.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, stop);
        answer.EnsureSuccessStatusCode();
        await using Stream from = await answer.Content.ReadAsStreamAsync(stop);
        await using FileStream to = File.Create(file);
        byte[] part = new byte[1 << 17];
        for (int n; (n = await from.ReadAsync(part, stop)) > 0;)
        {
            await to.WriteAsync(part.AsMemory(0, n), stop);
            if (answer.Content.Headers.ContentLength is { } all) progress.Report((double)to.Length / all);
        }
    }

    internal static (string Address, string Sha256) Pick(string release)
    {
        using JsonDocument d = JsonDocument.Parse(release);
        foreach (JsonElement asset in d.RootElement.GetProperty("assets").EnumerateArray())
            if (Wanted().IsMatch(asset.GetProperty("name").GetString()!) && asset.GetProperty("digest").GetString() is { } digest && digest.StartsWith("sha256:", StringComparison.Ordinal))
                return (asset.GetProperty("browser_download_url").GetString()!, digest["sha256:".Length..]);
        throw new InvalidDataException("ImageMagick's newest release has no file for this PC.");
    }
}
