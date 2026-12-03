using System.Runtime.InteropServices;
using System.Text;
using BeamKeep.Core;
using Microsoft.Win32.SafeHandles;
using static BeamKeep.Core.ProtocolStatus;

namespace BeamKeep.Windows;

public static partial class SafeVault
{
    // BeamKeep.App and BeamKeep.Host declare longPathAware, while non-manifest hosts such as
    // BeamKeep.Windows.Tests (and systems with LongPathsEnabled off) still fail beyond MAX_PATH
    // on plain paths. The \\?\ prefix skips Win32 normalization, so only a drive-absolute path
    // that normalization would leave unchanged may be opened.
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

    private const uint Synchronize = 0x00100000, DeleteAccess = 0x00010000, FileAttributeNormal = 0x80, ObjectCaseInsensitive = 0x40;
    private const uint NtFileOpen = 1, NtFileCreate = 2, NtFileOpenIf = 3, NtFileCreated = 2;
    private const uint NonDirectoryFile = 0x40, SynchronousIoNonAlert = 0x20;
    private const int FileDispositionInfo = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileDispositionInformation { [MarshalAs(UnmanagedType.U1)] public bool DeleteFile; }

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
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int fileInformationClass, ref FileDispositionInformation fileInformation, int bufferSize);
}
