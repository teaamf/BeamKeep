using System.Runtime.InteropServices;
using System.Text;
using BeamKeep.Core;
using Microsoft.Win32.SafeHandles;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public static partial class SafeVault
{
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

    public static bool DeleteTestNote(DestinationLocation location, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            (!System.Text.RegularExpressions.Regex.IsMatch(fileName, @"^capture-[0-9a-f]{32}\.md$", System.Text.RegularExpressions.RegexOptions.IgnoreCase) &&
             !System.Text.RegularExpressions.Regex.IsMatch(fileName, @"^source-v1-[0-9a-f]{64}\.md$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        using var chain = OpenChain(location.RootPath, location.Folder, location.RootIdentity, location.FolderIdentity);
        using var handle = OpenChild(chain, fileName, GenericRead | DeleteAccess, ShareNone, OpenExisting, out int openError, out _);
        if (handle.IsInvalid)
        {
            if (openError is ErrorFileNotFound or ErrorPathNotFound) return false;
            throw new BeamKeepException(Map(openError));
        }
        var info = Info(handle);
        if (!IsOrdinaryFile(info)) throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        using var stream = new FileStream(handle, FileAccess.Read, 4096, false);
        byte[] prefix = new byte[(int)Math.Min(512L, stream.Length)];
        stream.ReadExactly(prefix);
        string text = Encoding.UTF8.GetString(prefix);
        if (!text.Contains("BeamKeep test capture", StringComparison.Ordinal))
            throw new BeamKeepException(ErrorCodes.UnsafeDestination);
        var disposition = new FileDispositionInformation { DeleteFile = true };
        if (!SetFileInformationByHandle(handle, FileDispositionInfo, ref disposition, Marshal.SizeOf<FileDispositionInformation>()))
            throw new BeamKeepException(Map(Marshal.GetLastWin32Error()));
        return true;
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
}
