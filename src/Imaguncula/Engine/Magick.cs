// Licensed under the Apache License 2.0.
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace Imaguncula;

/// <summary>ImageMagick could not do it. The message is for the user.</summary>
internal class MagickException(string message) : Exception(message);

/// <summary>ImageMagick cannot start, because Windows does not have Microsoft's Visual C++ runtime.</summary>
internal sealed class RuntimeMissingException() : MagickException("ImageMagick needs a file from Microsoft that is not on this PC.");

/// <summary>Finds ImageMagick and runs it: a process of its own for each job, with the rules in Rules\policy.xml.</summary>
internal static class Magick
{
    /// <summary>The rules stop ImageMagick itself after two minutes; this catches one that does not listen.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(150);

    private const int DllNotFound = unchecked((int)0xC0000135);

    /// <summary>The copy Imaguncula got by itself. It is used only when there is no other.</summary>
    public static string OwnFolder => Path.Combine(AppContext.BaseDirectory, "ImageMagick");

    /// <summary>magick.exe of Roda's Spokes page, of ImageMagick's own setup, on the PATH, or Imaguncula's own copy. Null when there is none.</summary>
    public static string? Find()
    {
        using RegistryKey? setup = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\ImageMagick\Current");
        return new[] { Path.Combine(Roda.Common.RodaSettings.Folder, "ImageMagick"), setup?.GetValue("BinPath") as string }
            .Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            .Append(OwnFolder)
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => Path.Combine(f!.Trim('"'), "magick.exe"))
            .FirstOrDefault(File.Exists);
    }

    /// <summary>Runs one command in <paramref name="work"/> and gives back what it printed.</summary>
    /// <exception cref="RuntimeMissingException">It could not start without Microsoft's runtime.</exception>
    /// <exception cref="MagickException">It failed, or took too long.</exception>
    public static async Task<string> Run(string magick, string work, IEnumerable<string> arguments, CancellationToken stop)
    {
        var start = new ProcessStartInfo(magick, arguments)
        {
            WorkingDirectory = work, CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (string name in start.Environment.Keys.Where(k => k.StartsWith("MAGICK_", StringComparison.OrdinalIgnoreCase)).ToList())
            start.Environment.Remove(name);
        start.Environment["MAGICK_CONFIGURE_PATH"] = Path.Combine(AppContext.BaseDirectory, "Rules");
        start.Environment["MAGICK_TEMPORARY_PATH"] = work;

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(Limit);
        using var process = Process.Start(start)!;
        try
        {
            process.PriorityClass = ProcessPriorityClass.BelowNormal;
        }
        catch (InvalidOperationException) { }   // it has already ended
        Task<string> said = process.StandardOutput.ReadToEndAsync(CancellationToken.None), errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill();
            await process.WaitForExitAsync(CancellationToken.None);
            stop.ThrowIfCancellationRequested();
            throw new MagickException("It took more than two minutes, so Imaguncula stopped it.");
        }
        if (process.ExitCode == DllNotFound) throw new RuntimeMissingException();
        if (process.ExitCode != 0) throw new MagickException(await errors);
        return await said;
    }
}
