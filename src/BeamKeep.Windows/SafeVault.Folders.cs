using System.Runtime.InteropServices;
using System.Text;
using BeamKeep.Core;
using Microsoft.Win32.SafeHandles;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public static partial class SafeVault
{
    public static void ValidateDataDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) ||
            path.StartsWith("\\\\", StringComparison.Ordinal) || path.Length < 4 || path[1] != ':' ||
            path[2] != '\\' || path[3..].Contains(':') || path.Contains('/'))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var full = Path.GetFullPath(path).TrimEnd('\\');
        if (!string.Equals(full, path.TrimEnd('\\'), StringComparison.Ordinal))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        if (Directory.Exists(@"\\?\" + full))
        {
            using var guard = GuardDirectory(full);
            return;
        }
        if (File.Exists(@"\\?\" + full))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var drive = Path.GetPathRoot(full)!;
        if (new DriveInfo(drive).DriveFormat != "NTFS")
            throw new BeamKeepException(ErrorCodes.UnsupportedFilesystem);
        var parts = full[drive.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(InvalidComponent))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        string current = drive;
        using var rootGuard = OpenDirectory(current);
        foreach (var part in parts)
        {
            current = Path.Combine(current, part);
            if (!Directory.Exists(@"\\?\" + current))
            {
                if (File.Exists(@"\\?\" + current)) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
                break;
            }
            using var dirGuard = OpenDirectory(current);
        }
    }

    private static DirectoryChain OpenChain(string rootPath, string folder, string? expectedIdentity, string? expectedFolderIdentity)
    {
        if (string.IsNullOrWhiteSpace(rootPath) || !Path.IsPathFullyQualified(rootPath) ||
            rootPath.StartsWith("\\\\", StringComparison.Ordinal) || rootPath.Length < 3 || rootPath[1] != ':' ||
            rootPath[2] != '\\' || rootPath[3..].Contains(':') || rootPath.Contains('/') ||
            folder is null || Path.IsPathRooted(folder) || folder.Contains(':'))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var root = Path.GetFullPath(rootPath).TrimEnd('\\');
        if (root.Length == 2) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var relativeParts = folder.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        if (relativeParts.Any(InvalidComponent)) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var drive = Path.GetPathRoot(root)!;
        if (new DriveInfo(drive).DriveFormat != "NTFS") throw new BeamKeepException(ErrorCodes.UnsupportedFilesystem);
        var rootParts = root[drive.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        if (rootParts.Any(InvalidComponent)) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var chain = new DirectoryChain();
        try
        {
            string current = drive;
            chain.Add(OpenDirectory(current));
            foreach (var component in rootParts)
            {
                current = Path.Combine(current, component);
                chain.Add(OpenDirectory(current));
            }
            var rootInfo = Info(chain.Handles[^1]);
            chain.RootIdentity = Identity(rootInfo);
            if (expectedIdentity is not null && expectedIdentity != chain.RootIdentity)
                throw new BeamKeepException(ErrorCodes.DestinationChanged);
            foreach (var component in relativeParts)
            {
                current = Path.Combine(current, component);
                chain.Add(OpenDirectory(current));
            }
            chain.DestinationPath = current;
            var destinationInfo = Info(chain.Handles[^1]);
            chain.DestinationIdentity = Identity(destinationInfo);
            if (expectedFolderIdentity is not null && expectedFolderIdentity != chain.DestinationIdentity)
                throw new BeamKeepException(ErrorCodes.DestinationChanged);
            BeforeChildOpen?.Invoke(chain.DestinationPath);
            return chain;
        }
        catch { chain.Dispose(); throw; }
    }

    private static bool InvalidComponent(string component)
    {
        if (component is "." or ".." || component.EndsWith(' ') || component.EndsWith('.') ||
            component.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return true;
        string stem = component.Split('.')[0].ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
            (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && "123456789¹²³".Contains(stem[3]));
    }

    private static SafeFileHandle OpenDirectory(string path)
    {
        var handle = CreateFile(path, FileReadAttributes, ShareRead, IntPtr.Zero, OpenExisting, BackupSemantics | OpenReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid) { int code = Marshal.GetLastWin32Error(); handle.Dispose(); throw new BeamKeepException(Map(code)); }
        try
        {
            var info = Info(handle);
            if ((info.Attributes & DirectoryAttribute) == 0 || (info.Attributes & ReparsePointAttribute) != 0)
                throw new BeamKeepException(ErrorCodes.UnsupportedReparsePoint);
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    private static string Map(int code) => code switch
    {
        ErrorFileNotFound or ErrorPathNotFound => ErrorCodes.DestinationUnavailable,
        ErrorAccessDenied => ErrorCodes.PermissionDenied,
        ErrorSharingViolation or ErrorLockViolation => ErrorCodes.DestinationBusy,
        ErrorDiskFull => ErrorCodes.DiskFull,
        _ => ErrorCodes.DestinationIoError
    };

    // Mutate only ordinary files: one link, neither a directory nor a reparse point.
    private static bool IsOrdinaryFile(FileInformation info) =>
        (info.Attributes & (ReparsePointAttribute | DirectoryAttribute)) == 0 && info.Links == 1;

    private static string Identity(FileInformation info) => $"{info.Volume:x8}:{info.IndexHigh:x8}{info.IndexLow:x8}";

    private static FileInformation Info(SafeFileHandle handle)
    {
        if (!GetFileInformationByHandle(handle, out var info)) throw new BeamKeepException(ErrorCodes.DestinationIoError);
        return info;
    }

    private sealed class DirectoryChain : IDisposable
    {
        public List<SafeFileHandle> Handles { get; } = [];
        public string RootIdentity { get; set; } = "";
        public string DestinationPath { get; set; } = "";
        public string DestinationIdentity { get; set; } = "";
        public void Add(SafeFileHandle handle) => Handles.Add(handle);
        public void Dispose() { for (int i = Handles.Count - 1; i >= 0; i--) Handles[i].Dispose(); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileInformation
    {
        public uint Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Creation, Access, Write;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }
}
