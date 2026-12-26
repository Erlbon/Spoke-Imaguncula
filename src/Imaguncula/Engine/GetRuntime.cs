// Licensed under the Apache License 2.0.
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Imaguncula;

/// <summary>Gets Microsoft's Visual C++ runtime and starts its setup, when the user presses the button. ImageMagick's portable file needs
/// VCOMP140.dll from it, and a new Windows does not have it.</summary>
internal static class GetRuntime
{
    /// <summary>Microsoft's own address for the newest one.</summary>
    private const string Newest = "https://aka.ms/vc14/vc_redist.x64.exe";

    /// <exception cref="System.ComponentModel.Win32Exception">Windows did not start it, as when the user says no to the permission.</exception>
    public static async Task Run(IProgress<double> progress, CancellationToken stop)
    {
        string folder = Directory.CreateTempSubdirectory("Imaguncula-").FullName, file = Path.Combine(folder, "vc_redist.x64.exe");
        try
        {
            using var web = new HttpClient();
            await GetMagick.Download(web, Newest, file, progress, stop);
            // Held open, so that nothing can change the file between the check and the start.
            using FileStream held = File.OpenRead(file);
            if (!IsMicrosofts(file)) throw new InvalidDataException("The file is not signed by Microsoft. Imaguncula threw it away.");
            using Process setup = Process.Start(new ProcessStartInfo(file, "/install /passive /norestart") { UseShellExecute = true, Verb = "runas" })!;
            await setup.WaitForExitAsync(stop);
            // 1638: a newer one is there. 3010: Windows finishes it at the next restart.
            if (setup.ExitCode is not (0 or 1638 or 3010)) throw new InvalidDataException($"Microsoft's setup stopped with code {setup.ExitCode}.");
        }
        finally { Directory.Delete(folder, true); }
    }

    /// <summary>True when Windows trusts the signature in the file and the name on it is Microsoft Corporation.</summary>
    internal static bool IsMicrosofts(string file)
    {
        var info = new TrustFile { Size = Marshal.SizeOf<TrustFile>(), Path = file };
        IntPtr at = Marshal.AllocHGlobal(info.Size);
        Marshal.StructureToPtr(info, at, false);
        try
        {
            // No window (2), a file (1), and no state to close afterwards (0).
            var data = new TrustData { Size = Marshal.SizeOf<TrustData>(), Ui = 2, Choice = 1, File = at };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");   // the signature in the file itself
            if (WinVerifyTrust(-1, ref action, ref data) != 0) return false;
#pragma warning disable SYSLIB0057   // the certificate of a signed file has no newer loader
            using var signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(file));
#pragma warning restore SYSLIB0057
            return signer.GetNameInfo(X509NameType.SimpleName, false) == "Microsoft Corporation";
        }
        catch (CryptographicException) { return false; }
        finally
        {
            Marshal.DestroyStructure<TrustFile>(at);
            Marshal.FreeHGlobal(at);
        }
    }

    [DllImport("wintrust.dll")] private static extern int WinVerifyTrust(nint window, ref Guid action, ref TrustData data);

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustFile { public int Size; [MarshalAs(UnmanagedType.LPWStr)] public string Path; public nint Handle, Subject; }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData { public int Size; public nint Policy, Sip; public int Ui, Revocation, Choice; public nint File; public int State; public nint StateHandle, Url; public int Flags, Context; public nint Signatures; }
}
