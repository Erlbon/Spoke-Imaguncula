// Licensed under the Apache License 2.0.
using System.IO;
using System.Runtime.InteropServices;

namespace Imaguncula;

/// <summary>Puts copies in a "Smaller" folder beside the originals. Never writes over a file.</summary>
internal static class Copies
{
    public const string FolderName = "Smaller";

    /// <summary>Copies <paramref name="made"/> there under the original's name, with a number when the name is taken. Gives back the new path.
    /// When nothing can be written beside the original (a CD, somebody else's folder), the copy goes to the user's Pictures.</summary>
    public static string Put(string made, string original, string extension)
    {
        string name = Path.GetFileNameWithoutExtension(original);
        try
        {
            return PutIn(Path.Combine(Path.GetDirectoryName(original)!, FolderName), made, name, extension);
        }
        catch (Exception e) when (e is UnauthorizedAccessException || e is IOException io && (io.HResult & 0xFFFF) == WriteProtected)
        {
            return PutIn(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), FolderName), made, name, extension);
        }
    }

    private static string PutIn(string folder, string made, string name, string extension)
    {
        Directory.CreateDirectory(folder);
        for (int n = 1; ; n++)
        {
            string path = Path.Combine(folder, n == 1 ? name + extension : $"{name} ({n}){extension}");
            if (Path.Exists(path)) continue;
            FileStream to;
            try
            {
                to = new FileStream(path, FileMode.CreateNew);
            }
            catch (IOException) when (File.Exists(path)) { continue; }   // another program took the name just now
            try
            {
                using (to) using (FileStream from = File.OpenRead(made)) from.CopyTo(to);
            }
            catch (IOException)
            {
                File.Delete(path);   // the disk is full: half a picture is worse than none
                throw;
            }
            return path;
        }
    }

    private const int WriteProtected = 19;

    /// <summary>Puts files in the Recycle Bin. Windows asks first about a file it cannot put there. False when any was left.</summary>
    public static bool Recycle(IReadOnlyList<string> files, IntPtr window)
    {
        var job = new FileJob
        {
            Window = window, Function = 3, From = string.Join('\0', files) + "\0\0",
            Flags = AllowUndo | NoConfirmation | Silent | WarnWhenLostForGood,
        };
        return SHFileOperation(ref job) == 0 && !job.Stopped;
    }

    private const ushort Silent = 0x4, NoConfirmation = 0x10, AllowUndo = 0x40, WarnWhenLostForGood = 0x4000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileJob
    {
        public IntPtr Window;
        public uint Function;
        public string From;
        public string? To;
        public ushort Flags;
        [MarshalAs(UnmanagedType.Bool)] public bool Stopped;
        public IntPtr Names;
        public string? Title;
    }

    [DllImport("shell32.dll", EntryPoint = "SHFileOperationW", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref FileJob job);
}
