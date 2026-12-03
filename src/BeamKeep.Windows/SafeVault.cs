using System.Runtime.InteropServices;
using System.Text;
using BeamKeep.Core;
using Microsoft.Win32.SafeHandles;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed record LocalWriteResult(string Status, string? ErrorCode);

// Candidate local-NTFS implementation. Cloud reparse behavior is deliberately rejected
// until provider residency/containment experiments establish a supported policy.
public static partial class SafeVault
{
    // CreateFileW and BY_HANDLE_FILE_INFORMATION values used by this writer.
    private const uint GenericRead = 0x80000000, GenericReadWrite = 0xC0000000, FileReadAttributes = 0x80;
    private const uint ShareNone = 0, ShareRead = 1;
    private const uint CreateNew = 1, OpenExisting = 3, OpenAlways = 4;
    private const uint OpenReparsePoint = 0x00200000, BackupSemantics = 0x02000000;
    private const uint DirectoryAttribute = 0x10, ReparsePointAttribute = 0x400;
    private const int ErrorFileNotFound = 2, ErrorPathNotFound = 3, ErrorAccessDenied = 5, ErrorSharingViolation = 32,
        ErrorLockViolation = 33, ErrorFileExists = 80, ErrorDiskFull = 112, ErrorAlreadyExists = 183;

    // Test seam: runs after the folder chain is pinned and before any note is opened in it.
    // Thread-local, so a hook set by one test never fires for a concurrent writer.
    [ThreadStatic] internal static Action<string>? BeforeChildOpen;

    public static DestinationLocation Authorize(string destinationId, string rootPath, string folder)
    {
        using var chain = OpenChain(rootPath, folder, null, null);
        return new(destinationId, Path.GetFullPath(rootPath), folder, chain.RootIdentity, chain.DestinationIdentity);
    }

    internal static IDisposable GuardDirectory(string path) => OpenChain(path, "", null, null);

    internal static string EnsureSubdirectory(string parentDirectory, string childName)
    {
        if (InvalidComponent(childName) || childName.Contains('\\') || childName.Contains('/') || childName.Contains(':'))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        using var parentGuard = GuardDirectory(parentDirectory);
        string fullParent = Path.GetFullPath(parentDirectory).TrimEnd('\\');
        if (fullParent.Length == 2) fullParent += "\\";
        string child = Path.Combine(fullParent, childName);
        Directory.CreateDirectory(@"\\?\" + child);
        return child;
    }

    // Caller pins directory ancestry for the lifetime of this stream. Never follow
    // a final-component reparse point or mutate a file with aliases.
    internal static FileStream OpenDataFile(string path, bool create, bool write)
    {
        var handle = CreateFile(path, write ? GenericReadWrite : GenericRead, write ? ShareNone : ShareRead,
            IntPtr.Zero, create ? CreateNew : OpenExisting, OpenReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            int code = Marshal.GetLastWin32Error(); handle.Dispose();
            throw new BeamKeepException(code is ErrorFileExists or ErrorAlreadyExists ? ErrorCodes.OperationAlreadyExists : Map(code));
        }
        try
        {
            var info = Info(handle);
            if (!IsOrdinaryFile(info))
                throw new BeamKeepException(ErrorCodes.UnsafeDestination);
            return new FileStream(handle, write ? FileAccess.ReadWrite : FileAccess.Read);
        }
        catch { handle.Dispose(); throw; }
    }

    internal static bool ValidNoteFileName(string? name) => !string.IsNullOrWhiteSpace(name) &&
        name.Length <= 255 && !InvalidComponent(name) && !name.Contains('/') && !name.Contains('\\') &&
        name.EndsWith(".md", StringComparison.OrdinalIgnoreCase);

    // Authorize the name inside a pinned folder, rather than a file ID: note editors
    // commonly save by replacing the file. Each delivery validates the opened file anew.
    public static DestinationLocation AuthorizeExisting(string destinationId, string rootPath, string folder, string noteFileName)
    {
        if (!ValidNoteFileName(noteFileName)) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        using var chain = OpenChain(rootPath, folder, null, null);
        using var handle = OpenExistingNote(chain, noteFileName, write: false);
        using var stream = new FileStream(handle, FileAccess.Read);
        byte[] prior = ReadEditableNote(stream);
        try { return new(destinationId, Path.GetFullPath(rootPath), folder, chain.RootIdentity, chain.DestinationIdentity, noteFileName); }
        finally { Array.Clear(prior); }
    }
}
