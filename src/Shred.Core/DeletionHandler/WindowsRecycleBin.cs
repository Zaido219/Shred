using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Shred.Core.DeletionHandler;

internal sealed class WindowsRecycleBin : IRecycleBin
{
    private const uint FileOperationDelete = 3;
    private const ushort Silent = 0x0004;
    private const ushort NoConfirmation = 0x0010;
    private const ushort AllowUndo = 0x0040;
    private const ushort NoErrorUi = 0x0400;
    private const ushort NoConfirmMakeDirectory = 0x0200;

    public bool TryMoveToRecycleBin(string path, out string? failureReason)
    {
        if (!OperatingSystem.IsWindows())
        {
            failureReason = "Sending files to the Recycle Bin is supported only on Windows.";
            return false;
        }

        var operation = new FileOperation
        {
            Function = FileOperationDelete,
            From = path + '\0' + '\0',
            Flags = (ushort)(Silent | NoConfirmation | AllowUndo | NoErrorUi | NoConfirmMakeDirectory)
        };

        int result = SHFileOperation(ref operation);
        if (result != 0)
        {
            failureReason = new Win32Exception(result).Message;
            return false;
        }

        if (operation.AnyOperationsAborted)
        {
            failureReason = "The Windows Shell aborted the Recycle Bin operation.";
            return false;
        }

        failureReason = null;
        return true;
    }

    [DllImport("shell32.dll", EntryPoint = "SHFileOperationW", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref FileOperation operation);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileOperation
    {
        public IntPtr WindowHandle;
        public uint Function;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string From;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? To;
        public ushort Flags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool AnyOperationsAborted;
        public IntPtr NameMappings;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? ProgressTitle;
    }
}
