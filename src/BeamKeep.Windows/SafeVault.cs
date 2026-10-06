using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace BeamKeep.Windows;

public sealed record LocalWriteResult(string Status, string? ErrorCode);

// Candidate local-NTFS implementation. Cloud reparse behavior is deliberately rejected
// until provider residency/containment experiments establish a supported policy.
public static class SafeVault
{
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
        var handle = CreateFile(path, write ? 0xC0000000u : 0x80000000u, write ? 0u : 1u,
            IntPtr.Zero, create ? 1u : 3u, 0x00200000, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            int code = Marshal.GetLastWin32Error(); handle.Dispose();
            throw new BeamKeepException(code is 80 or 183 ? "OPERATION_ALREADY_EXISTS" : Map(code));
        }
        try
        {
            var info = Info(handle);
            if ((info.Attributes & (0x400 | 0x10)) != 0 || info.Links != 1)
                throw new BeamKeepException("UNSAFE_DESTINATION");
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
        if (!ValidNoteFileName(noteFileName)) throw new BeamKeepException("UNSAFE_DESTINATION");
        using var chain = OpenChain(rootPath, folder, null, null);
        using var handle = OpenExistingNote(Path.Combine(chain.DestinationPath, noteFileName), write: false);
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
        if (operationId == Guid.Empty || content.Length is 0 or > 2_097_152) return new("rejected", "INVALID_CAPTURE");
        if (!ValidNoteFileName(location.NoteFileName)) return new("rejected", "UNSAFE_DESTINATION");
        bool changed = false;
        byte[] prior = [], addition = [], actual = [];
        try
        {
            using var chain = OpenChain(location.RootPath, location.Folder, location.RootIdentity, location.FolderIdentity);
            using var handle = OpenExistingNote(Path.Combine(chain.DestinationPath, location.NoteFileName!), write: true);
            using var stream = new FileStream(handle, FileAccess.ReadWrite);
            prior = ReadEditableNote(stream);
            var utf8 = new UTF8Encoding(false, true);
            string text = utf8.GetString(prior);
            string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            string separator = text.Length == 0 || text == "\uFEFF" || text.EndsWith(newline + newline, StringComparison.Ordinal) ? ""
                : text.EndsWith(newline, StringComparison.Ordinal) ? newline : newline + newline;
            addition = utf8.GetBytes(separator + utf8.GetString(content).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\n", newline, StringComparison.Ordinal));
            if (prior.Length + addition.Length > ManagedNoteFormat.MaximumNoteBytes) return new("rejected", "NOTE_TOO_LARGE");
            if (!OperationReservations.TryReserve(dataDirectory, operationId)) return new("unknown", "OPERATION_ALREADY_EXISTS");
            changed = true;
            stream.Write(addition);
            stream.Flush(true);
            stream.Position = 0;
            actual = new byte[prior.Length + addition.Length];
            stream.ReadExactly(actual);
            if (stream.Length != actual.Length || !actual.AsSpan(0, prior.Length).SequenceEqual(prior) ||
                !actual.AsSpan(prior.Length).SequenceEqual(addition)) return new("unknown", "WRITE_VERIFICATION_FAILED");
            return new("confirmed", null);
        }
        catch (BeamKeepException ex) { return new(changed ? "partial" : "rejected", ex.Code); }
        catch (UnauthorizedAccessException) { return new(changed ? "partial" : "rejected", "PERMISSION_DENIED"); }
        catch (IOException) { return new(changed ? "partial" : "rejected", "DESTINATION_IO_ERROR"); }
        catch (DecoderFallbackException) { return new("rejected", "INVALID_NOTE_ENCODING"); }
        catch (ArgumentException) { return new(changed ? "partial" : "rejected", "UNSAFE_DESTINATION"); }
        catch (NotSupportedException) { return new(changed ? "partial" : "rejected", "UNSAFE_DESTINATION"); }
        finally { Array.Clear(prior); Array.Clear(addition); Array.Clear(actual); }
    }

    private static SafeFileHandle OpenExistingNote(string file, bool write)
    {
        var handle = CreateFile(file, write ? 0xC0000000u : 0x80000000u, write ? 0u : 1u, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
        if (handle.IsInvalid) { int code = Marshal.GetLastWin32Error(); handle.Dispose(); throw new BeamKeepException(Map(code)); }
        try
        {
            var info = Info(handle);
            if ((info.Attributes & (0x400 | 0x10)) != 0 || info.Links != 1) throw new BeamKeepException("UNSAFE_DESTINATION");
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    private static byte[] ReadEditableNote(FileStream stream)
    {
        if (stream.Length > ManagedNoteFormat.MaximumNoteBytes) throw new BeamKeepException("NOTE_TOO_LARGE");
        byte[] bytes = new byte[(int)stream.Length];
        try
        {
            stream.ReadExactly(bytes);
            string text = new UTF8Encoding(false, true).GetString(bytes);
            if (text.Contains('\0')) throw new BeamKeepException("INVALID_NOTE_ENCODING");
            return bytes;
        }
        catch (DecoderFallbackException) { Array.Clear(bytes); throw new BeamKeepException("INVALID_NOTE_ENCODING"); }
        catch { Array.Clear(bytes); throw; }
    }

    public static LocalWriteResult Create(DestinationLocation location, Guid operationId, byte[] content)
    {
        if (operationId == Guid.Empty || content.Length > 2_097_152) return new("rejected", "INVALID_CAPTURE");
        bool created = false;
        try
        {
            using var chain = OpenChain(location.RootPath, location.Folder, location.RootIdentity, location.FolderIdentity);
            string file = Path.Combine(chain.DestinationPath, $"capture-{operationId:N}.md");
            using var handle = CreateFile(file, 0xC0000000, 1, IntPtr.Zero, 1, 0x00200000, IntPtr.Zero);
            if (handle.IsInvalid)
            {
                int error = Marshal.GetLastWin32Error();
                return error is 80 or 183 ? new("unknown", "OPERATION_ALREADY_EXISTS") : new("rejected", Map(error));
            }
            created = true;
            var information = Info(handle);
            if ((information.Attributes & 0x400) != 0 || information.Links != 1)
                return new("partial", "UNSAFE_DESTINATION");
            using var stream = new FileStream(handle, FileAccess.ReadWrite);
            stream.Write(content);
            stream.Flush(true);
            stream.Position = 0;
            byte[] actual = new byte[content.Length];
            stream.ReadExactly(actual);
            if (stream.Length != content.Length || !actual.AsSpan().SequenceEqual(content))
                return new("unknown", "WRITE_VERIFICATION_FAILED");
            return new("confirmed", null);
        }
        catch (BeamKeepException ex) { return new(created ? "partial" : "rejected", ex.Code); }
        catch (UnauthorizedAccessException) { return new(created ? "partial" : "rejected", "PERMISSION_DENIED"); }
        catch (IOException) { return new(created ? "partial" : "rejected", "DESTINATION_IO_ERROR"); }
        catch (ArgumentException) { return new(created ? "partial" : "rejected", "UNSAFE_DESTINATION"); }
        catch (NotSupportedException) { return new(created ? "partial" : "rejected", "UNSAFE_DESTINATION"); }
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
            string file = Path.Combine(chain.DestinationPath, $"source-v1-{sourceKey}.md");
            using var handle = CreateFile(file, 0xC0000000, 0, IntPtr.Zero, 4, 0x00200000, IntPtr.Zero);
            int openError = Marshal.GetLastWin32Error();
            if (handle.IsInvalid) return new("rejected", Map(openError));
            bool existed = openError == 183;
            changed = !existed;
            var information = Info(handle);
            if ((information.Attributes & (0x400 | 0x10)) != 0 || information.Links != 1)
                return new(changed ? "partial" : "rejected", "UNSAFE_DESTINATION");
            using var stream = new FileStream(handle, FileAccess.ReadWrite);
            if (stream.Length > ManagedNoteFormat.MaximumNoteBytes) return new("rejected", "MANAGED_NOTE_TOO_LARGE");
            if (existed)
            {
                prior = new byte[(int)stream.Length];
                stream.ReadExactly(prior);
                var operations = ManagedNoteFormat.Inspect(prior, sourceKey);
                if (operations.Contains(operationId)) return new("unknown", "OPERATION_ALREADY_EXISTS");
            }
            else prior = header;
            if (prior.Length + addition.Length > ManagedNoteFormat.MaximumNoteBytes)
                return new(changed ? "partial" : "rejected", "MANAGED_NOTE_TOO_LARGE");
            changed = true;
            if (!existed) stream.Write(prior);
            stream.Write(addition);
            stream.Flush(true);
            stream.Position = 0;
            actual = new byte[prior.Length + addition.Length];
            stream.ReadExactly(actual);
            if (stream.Length != actual.Length || !actual.AsSpan(0, prior.Length).SequenceEqual(prior) ||
                !actual.AsSpan(prior.Length).SequenceEqual(addition)) return new("unknown", "WRITE_VERIFICATION_FAILED");
            return new("confirmed", null);
        }
        catch (BeamKeepException ex) { return new(changed ? "partial" : "rejected", ex.Code); }
        catch (UnauthorizedAccessException) { return new(changed ? "partial" : "rejected", "PERMISSION_DENIED"); }
        catch (IOException) { return new(changed ? "partial" : "rejected", "DESTINATION_IO_ERROR"); }
        catch (ArgumentException) { return new(changed ? "partial" : "rejected", "INVALID_CAPTURE"); }
        catch (NotSupportedException) { return new(changed ? "partial" : "rejected", "UNSAFE_DESTINATION"); }
        finally { Array.Clear(prior); Array.Clear(addition); Array.Clear(actual); }
    }
    private static DirectoryChain OpenChain(string rootPath, string folder, string? expectedIdentity, string? expectedFolderIdentity)
    {
        if (string.IsNullOrWhiteSpace(rootPath) || !Path.IsPathFullyQualified(rootPath) ||
            rootPath.StartsWith("\\\\", StringComparison.Ordinal) || rootPath.Length < 3 || rootPath[1] != ':' ||
            rootPath[2] != '\\' || rootPath[3..].Contains(':') || rootPath.Contains('/') ||
            folder is null || Path.IsPathRooted(folder) || folder.Contains(':'))
            throw new BeamKeepException("UNSAFE_DESTINATION");
        var root = Path.GetFullPath(rootPath).TrimEnd('\\');
        if (root.Length == 2) throw new BeamKeepException("UNSAFE_DESTINATION");
        var relativeParts = folder.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        if (relativeParts.Any(InvalidComponent)) throw new BeamKeepException("UNSAFE_DESTINATION");
        var drive = Path.GetPathRoot(root)!;
        if (new DriveInfo(drive).DriveFormat != "NTFS") throw new BeamKeepException("UNSUPPORTED_FILESYSTEM");
        var rootParts = root[drive.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        if (rootParts.Any(InvalidComponent)) throw new BeamKeepException("UNSAFE_DESTINATION");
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
            chain.RootIdentity = $"{rootInfo.Volume:x8}:{rootInfo.IndexHigh:x8}{rootInfo.IndexLow:x8}";
            if (expectedIdentity is not null && expectedIdentity != chain.RootIdentity)
                throw new BeamKeepException("DESTINATION_CHANGED");
            foreach (var component in relativeParts)
            {
                current = Path.Combine(current, component);
                chain.Add(OpenDirectory(current));
            }
            chain.DestinationPath = current;
            var destinationInfo = Info(chain.Handles[^1]);
            chain.DestinationIdentity = $"{destinationInfo.Volume:x8}:{destinationInfo.IndexHigh:x8}{destinationInfo.IndexLow:x8}";
            if (expectedFolderIdentity is not null && expectedFolderIdentity != chain.DestinationIdentity)
                throw new BeamKeepException("DESTINATION_CHANGED");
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
        var handle = CreateFile(path, 0x80, 1, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
        if (handle.IsInvalid) { int code = Marshal.GetLastWin32Error(); handle.Dispose(); throw new BeamKeepException(Map(code)); }
        try
        {
            var info = Info(handle);
            if ((info.Attributes & 0x10) == 0 || (info.Attributes & 0x400) != 0)
                throw new BeamKeepException("UNSUPPORTED_REPARSE_POINT");
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    private static string Map(int code) => code switch
    {
        2 or 3 => "DESTINATION_UNAVAILABLE",
        5 => "PERMISSION_DENIED",
        32 or 33 => "DESTINATION_BUSY",
        112 => "DISK_FULL",
        _ => "DESTINATION_IO_ERROR"
    };

    private static FileInformation Info(SafeFileHandle handle)
    {
        if (!GetFileInformationByHandle(handle, out var info)) throw new BeamKeepException("DESTINATION_IO_ERROR");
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

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
        uint disposition, uint attributes, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation information);
}

