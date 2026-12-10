using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MediaExtractor.Devices;

/// <summary>Shell32 entry points, GUIDs and property keys, plus small wrappers around them.</summary>
[SupportedOSPlatform("windows")]
internal static class ShellNative
{
    public const uint SfgaoStream = 0x00400000;
    public const uint SfgaoFolder = 0x20000000;
    public const uint SfgaoFileSystem = 0x40000000;

    public static readonly Guid BhidEnumItems = new("94F60519-2850-4924-AA5A-D15E84868039");
    public static readonly Guid BhidStream = new("1CEBB3AB-7C10-499A-A417-92CA16C4CB83");
    public static readonly Guid IidStream = new("0000000C-0000-0000-C000-000000000046");

    public static readonly PropertyKey Size = new(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 12);
    public static readonly PropertyKey DateModified = new(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 14);
    public static readonly PropertyKey DateCreated = new(new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), 15);
    public static readonly PropertyKey FileName = new(new Guid("41CF5AE0-F75A-4806-BD87-59C7D9248EB9"), 100);

    /// <summary>FOLDERID_ComputerFolder: "This PC", the parent of connected phones.</summary>
    private static readonly Guid FolderIdComputer = new("0AC0837C-BBF8-452A-850D-79D08E667CA7");

    public static IShellItem2 GetComputerFolder()
    {
        Guid folderId = FolderIdComputer;
        Guid iid = typeof(IShellItem2).GUID;
        SHGetKnownFolderItem(ref folderId, 0, IntPtr.Zero, ref iid, out object item);
        return (IShellItem2)item;
    }

    public static object BindToHandler(IShellItem2 item, Guid handler, Guid iid)
    {
        item.BindToHandler(IntPtr.Zero, ref handler, ref iid, out object result);
        return result;
    }

    /// <summary>Releases a COM object right away instead of waiting for the garbage collector.</summary>
    public static void Release(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.ReleaseComObject(comObject);
        }
    }

    [DllImport("shell32.dll", PreserveSig = false)]
    private static extern void SHGetKnownFolderItem(
        ref Guid rfid,
        uint flags,
        IntPtr hToken,
        ref Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out object ppv);
}
