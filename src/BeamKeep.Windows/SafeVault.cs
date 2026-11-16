using System.Runtime.InteropServices;
using System.Text;
using BeamKeep.Core;
using Microsoft.Win32.SafeHandles;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public sealed record LocalWriteResult(string Status, string? ErrorCode);

// Candidate local-NTFS implementation. Cloud reparse behavior is deliberately rejected
// until provider residency/containment experiments establish a supported policy.
public static class SafeVault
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

    // An operation is reserved durably before the first write. A crash at any later
    // point leaves an uncertain receipt; replay never appends again, even if the user
    // subsequently edits or replaces the note. The receipt contains no captured text.
    public static LocalWriteResult AppendExisting(DestinationLocation location, Guid operationId, byte[] content, string dataDirectory)
    {
        if (operationId == Guid.Empty || content.Length is 0 or > Limits.MaxRenderedCaptureBytes) return new(Rejected, ErrorCodes.InvalidCapture);
        if (!ValidNoteFileName(location.NoteFileName)) return new(Rejected, ErrorCodes.UnsafeDestination);
        bool changed = false;
        byte[] prior = [], addition = [], actual = [];
        try
        {
            using var chain = OpenChain(location.RootPath, location.Folder, location.RootIdentity, location.FolderIdentity);
            using var handle = OpenExistingNote(chain, location.NoteFileName!, write: true);
            using var stream = new FileStream(handle, FileAccess.ReadWrite);
            prior = ReadEditableNote(stream);
            var utf8 = new UTF8Encoding(false, true);
            string text = utf8.GetString(prior);
            string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            string separator = text.Length == 0 || text == "\uFEFF" || text.EndsWith(newline + newline, StringComparison.Ordinal) ? ""
                : text.EndsWith(newline, StringComparison.Ordinal) ? newline : newline + newline;
            addition = utf8.GetBytes(separator + utf8.GetString(content).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\n", newline, StringComparison.Ordinal));
            if (prior.Length + addition.Length > ManagedNoteFormat.MaximumNoteBytes) return new(Rejected, ErrorCodes.NoteTooLarge);
            if (!OperationReservations.TryReserve(dataDirectory, operationId)) return new(Unknown, ErrorCodes.OperationAlreadyExists);
            changed = true;
            stream.Write(addition);
            stream.Flush(true);
            stream.Position = 0;
            actual = new byte[prior.Length + addition.Length];
            stream.ReadExactly(actual);
            if (stream.Length != actual.Length || !actual.AsSpan(0, prior.Length).SequenceEqual(prior) ||
                !actual.AsSpan(prior.Length).SequenceEqual(addition)) return new(Unknown, ErrorCodes.WriteVerificationFailed);
            return new(Confirmed, null);
        }
        // DecoderFallbackException is an ArgumentException; classify it first.
        catch (DecoderFallbackException) { return new(Rejected, ErrorCodes.InvalidNoteEncoding); }
        catch (Exception ex) when (Failure(ex, changed, ErrorCodes.UnsafeDestination) is { } failure) { return failure; }
        finally { Array.Clear(prior); Array.Clear(addition); Array.Clear(actual); }
    }

    private static SafeFileHandle OpenExistingNote(DirectoryChain chain, string name, bool write)
    {
        var handle = OpenChild(chain, name, write ? GenericReadWrite : GenericRead, write ? ShareNone : ShareRead, OpenExisting, out int code, out _);
        if (handle.IsInvalid) { handle.Dispose(); throw new BeamKeepException(Map(code)); }
        try
        {
            var info = Info(handle);
            if (!IsOrdinaryFile(info)) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    private static byte[] ReadEditableNote(FileStream stream)
    {
        if (stream.Length > ManagedNoteFormat.MaximumNoteBytes) throw new BeamKeepException(ErrorCodes.NoteTooLarge);
        byte[] bytes = new byte[(int)stream.Length];
        try
        {
            stream.ReadExactly(bytes);
            string text = new UTF8Encoding(false, true).GetString(bytes);
            if (text.Contains('\0')) throw new BeamKeepException(ErrorCodes.InvalidNoteEncoding);
            return bytes;
        }
        catch (DecoderFallbackException) { Array.Clear(bytes); throw new BeamKeepException(ErrorCodes.InvalidNoteEncoding); }
        catch { Array.Clear(bytes); throw; }
    }

    public static LocalWriteResult Create(DestinationLocation location, Guid operationId, byte[] content)
    {
        if (operationId == Guid.Empty || content.Length > Limits.MaxRenderedCaptureBytes) return new(Rejected, ErrorCodes.InvalidCapture);
        bool created = false;
        try
        {
            using var chain = OpenChain(location.RootPath, location.Folder, location.RootIdentity, location.FolderIdentity);
            using var handle = OpenChild(chain, $"capture-{operationId:N}.md", GenericReadWrite, ShareRead, CreateNew, out int error, out _);
            if (handle.IsInvalid)
            {
                return error is ErrorFileExists or ErrorAlreadyExists ? new(Unknown, ErrorCodes.OperationAlreadyExists) : new(Rejected, Map(error));
            }
            created = true;
            var information = Info(handle);
            if ((information.Attributes & ReparsePointAttribute) != 0 || information.Links != 1)
                return new(Partial, ErrorCodes.UnsafeDestination);
            using var stream = new FileStream(handle, FileAccess.ReadWrite);
            stream.Write(content);
            stream.Flush(true);
            stream.Position = 0;
            byte[] actual = new byte[content.Length];
            stream.ReadExactly(actual);
            if (stream.Length != content.Length || !actual.AsSpan().SequenceEqual(content))
                return new(Unknown, ErrorCodes.WriteVerificationFailed);
            return new(Confirmed, null);
        }
        catch (Exception ex) when (Failure(ex, created, ErrorCodes.UnsafeDestination) is { } failure) { return failure; }
    }

    // Experimental until concurrency/failure-injection and independent audit gates pass.
    public static LocalWriteResult Append(DestinationLocation location, string sourceKey, Guid operationId, byte[] content)
    {
        bool changed = false;
        byte[] prior = [], addition = [], actual = [];
        try
        {
            var header = ManagedNoteFormat.Start(sourceKey);
            addition = ManagedNoteFormat.Block(operationId, content);
            using var chain = OpenChain(location.RootPath, location.Folder, location.RootIdentity, location.FolderIdentity);
            using var handle = OpenChild(chain, $"source-v1-{sourceKey}.md", GenericReadWrite, ShareNone, OpenAlways, out int openError, out bool createdNew);
            if (handle.IsInvalid) return new(Rejected, Map(openError));
            bool existed = !createdNew;
            changed = !existed;
            var information = Info(handle);
            if (!IsOrdinaryFile(information))
                return new(changed ? Partial : Rejected, ErrorCodes.UnsafeDestination);
            using var stream = new FileStream(handle, FileAccess.ReadWrite);
            if (stream.Length > ManagedNoteFormat.MaximumNoteBytes) return new(Rejected, ErrorCodes.ManagedNoteTooLarge);
            if (existed)
            {
                prior = new byte[(int)stream.Length];
                stream.ReadExactly(prior);
                var operations = ManagedNoteFormat.Inspect(prior, sourceKey);
                if (operations.Contains(operationId)) return new(Unknown, ErrorCodes.OperationAlreadyExists);
            }
            else prior = header;
            if (prior.Length + addition.Length > ManagedNoteFormat.MaximumNoteBytes)
                return new(changed ? Partial : Rejected, ErrorCodes.ManagedNoteTooLarge);
            changed = true;
            if (!existed) stream.Write(prior);
            stream.Write(addition);
            stream.Flush(true);
            stream.Position = 0;
            actual = new byte[prior.Length + addition.Length];
            stream.ReadExactly(actual);
            if (stream.Length != actual.Length || !actual.AsSpan(0, prior.Length).SequenceEqual(prior) ||
                !actual.AsSpan(prior.Length).SequenceEqual(addition)) return new(Unknown, ErrorCodes.WriteVerificationFailed);
            return new(Confirmed, null);
        }
        catch (Exception ex) when (Failure(ex, changed, ErrorCodes.InvalidCapture) is { } failure) { return failure; }
        finally { Array.Clear(prior); Array.Clear(addition); Array.Clear(actual); }
    }

    // One outcome mapping for every writer: before mutation a failure is a known
    // rejection; once mutation began it is partial. Unlisted exception types propagate.
    private static LocalWriteResult? Failure(Exception exception, bool mutated, string argumentCode)
    {
        string status = mutated ? Partial : Rejected;
        return exception switch
        {
            BeamKeepException known => new(status, known.Code),
            UnauthorizedAccessException => new(status, ErrorCodes.PermissionDenied),
            IOException => new(status, ErrorCodes.DestinationIoError),
            ArgumentException => new(status, argumentCode),
            NotSupportedException => new(status, ErrorCodes.UnsafeDestination),
            _ => null
        };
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

    // The executables do not declare longPathAware, and LongPathsEnabled is off by default,
    // so a plain path fails beyond MAX_PATH. The prefix skips Win32 normalization, so only a
    // drive-absolute path that normalization would leave unchanged may be opened.
    private static SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
        uint disposition, uint attributes, IntPtr template)
    {
        if (name.Length < 3 || !char.IsAsciiLetter(name[0]) || name[1] != ':' || name[2] != '\\' || name.Contains('/') ||
            !string.Equals(Path.GetFullPath(name), name, StringComparison.Ordinal))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        return CreateFileW(@"\\?\" + name, access, share, security, disposition, attributes, template);
    }

    // Notes are opened relative to the pinned destination handle, never by path: a folder
    // moved or replaced by a junction after OpenChain cannot redirect the write. The handle
    // follows the authorized folder identity wherever that folder now is.
    private static SafeFileHandle OpenChild(DirectoryChain chain, string name, uint access, uint share, uint disposition,
        out int error, out bool created)
    {
        if (name.Length is 0 or > 255 || InvalidComponent(name) || name.Contains('\\') || name.Contains('/') || name.Contains(':'))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        uint ntDisposition = disposition switch
        {
            CreateNew => NtFileCreate, OpenExisting => NtFileOpen, OpenAlways => NtFileOpenIf,
            _ => throw new BeamKeepException(ErrorCodes.UnsafeDestination)
        };
        var directory = chain.Handles[^1];
        bool referenced = false;
        IntPtr buffer = Marshal.StringToHGlobalUni(name), objectName = Marshal.AllocHGlobal(Marshal.SizeOf<UnicodeString>());
        try
        {
            directory.DangerousAddRef(ref referenced);
            ushort bytes = (ushort)(name.Length * 2);
            Marshal.StructureToPtr(new UnicodeString { Length = bytes, MaximumLength = bytes, Buffer = buffer }, objectName, false);
            var attributes = new ObjectAttributes
            {
                Length = Marshal.SizeOf<ObjectAttributes>(), RootDirectory = directory.DangerousGetHandle(),
                ObjectName = objectName, Attributes = ObjectCaseInsensitive
            };
            int status = NtCreateFile(out var handle, access | Synchronize | FileReadAttributes, ref attributes, out var io, IntPtr.Zero,
                FileAttributeNormal, share, ntDisposition, NonDirectoryFile | SynchronousIoNonAlert | OpenReparsePoint, IntPtr.Zero, 0);
            error = status < 0 ? RtlNtStatusToDosError(status) : 0;
            created = status >= 0 && io.Information == (IntPtr)NtFileCreated;
            return handle;
        }
        finally
        {
            if (referenced) directory.DangerousRelease();
            Marshal.FreeHGlobal(objectName); Marshal.FreeHGlobal(buffer);
        }
    }

    private const uint Synchronize = 0x00100000, FileAttributeNormal = 0x80, ObjectCaseInsensitive = 0x40;
    private const uint NtFileOpen = 1, NtFileCreate = 2, NtFileOpenIf = 3, NtFileCreated = 2;
    private const uint NonDirectoryFile = 0x40, SynchronousIoNonAlert = 0x20;

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString { public ushort Length, MaximumLength; public IntPtr Buffer; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ObjectAttributes
    {
        public int Length;
        public IntPtr RootDirectory, ObjectName;
        public uint Attributes;
        public IntPtr SecurityDescriptor, SecurityQualityOfService;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoStatusBlock { public IntPtr Status, Information; }

    [DllImport("ntdll.dll")]
    private static extern int NtCreateFile(out SafeFileHandle handle, uint access, ref ObjectAttributes attributes, out IoStatusBlock status,
        IntPtr allocationSize, uint fileAttributes, uint share, uint disposition, uint options, IntPtr extendedAttributes, uint extendedAttributesLength);

    [DllImport("ntdll.dll")]
    private static extern int RtlNtStatusToDosError(int status);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security,
        uint disposition, uint attributes, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation information);
}

