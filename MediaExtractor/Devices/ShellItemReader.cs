using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MediaExtractor.Devices;

/// <summary>Reads the metadata of shell items and lists the children of shell folders.</summary>
[SupportedOSPlatform("windows")]
internal static class ShellItemReader
{
    private const int SOk = 0;

    private static readonly long MaxFileTime = DateTime.MaxValue.ToFileTimeUtc();

    public static ShellItemInfo Read(IShellItem2 item)
    {
        item.GetAttributes(ShellNative.SfgaoFolder | ShellNative.SfgaoStream | ShellNative.SfgaoFileSystem, out uint attributes);
        bool isDirectory = (attributes & ShellNative.SfgaoFolder) != 0 && (attributes & ShellNative.SfgaoStream) == 0;
        bool isFileSystem = (attributes & ShellNative.SfgaoFileSystem) != 0;

        string name = GetName(item, isDirectory);

        DateTime? createdUtc = GetTime(item, ShellNative.DateCreated);
        DateTime modifiedUtc = GetTime(item, ShellNative.DateModified) ?? createdUtc ?? DateTime.MinValue;
        long size = isDirectory ? 0 : GetSize(item);

        return new ShellItemInfo(name, isDirectory, isFileSystem, size, createdUtc, modifiedUtc);
    }

    /// <summary>Returns the children of a shell folder. The caller owns them and must release them.</summary>
    public static List<IShellItem2> EnumerateChildren(IShellItem2 folder)
    {
        var children = new List<IShellItem2>();
        var enumerator = (IEnumShellItems)ShellNative.BindToHandler(folder, ShellNative.BhidEnumItems, typeof(IEnumShellItems).GUID);
        try
        {
            while (true)
            {
                int result = enumerator.Next(1, out object? child, out uint fetched);
                if (result < 0)
                {
                    Marshal.ThrowExceptionForHR(result);
                }

                if (result != SOk || fetched == 0 || child is null)
                {
                    break;
                }

                children.Add((IShellItem2)child);
            }
        }
        catch
        {
            children.ForEach(ShellNative.Release);
            throw;
        }
        finally
        {
            ShellNative.Release(enumerator);
        }

        return children;
    }

    /// <summary>
    /// Folders (and devices and storages) use the name Explorer shows. Files use System.FileName,
    /// because the display name hides the extension when Explorer is set to do so.
    /// </summary>
    private static string GetName(IShellItem2 item, bool isDirectory)
    {
        if (!isDirectory && GetString(item, ShellNative.FileName) is { Length: > 0 } fileName)
        {
            return fileName;
        }

        item.GetDisplayName(Sigdn.NormalDisplay, out string displayName);
        return displayName;
    }

    private static string? GetString(IShellItem2 item, PropertyKey key) =>
        item.GetString(ref key, out string? value) == SOk ? value : null;

    private static DateTime? GetTime(IShellItem2 item, PropertyKey key) =>
        item.GetFileTime(ref key, out long fileTime) == SOk && fileTime > 0 && fileTime <= MaxFileTime
            ? DateTime.FromFileTimeUtc(fileTime)
            : null;

    private static long GetSize(IShellItem2 item)
    {
        PropertyKey key = ShellNative.Size;
        if (item.GetUInt64(ref key, out ulong size) != SOk)
        {
            return 0;
        }

        return size > long.MaxValue ? long.MaxValue : (long)size;
    }
}
