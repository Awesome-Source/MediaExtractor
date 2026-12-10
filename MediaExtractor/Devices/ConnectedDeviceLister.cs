using System.Security;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Devices;

/// <summary>
/// Describes the connected portable devices and their storages as ready-to-paste mtp:// paths.
/// Shown when a configured mtp:// path does not exist.
/// </summary>
public sealed class ConnectedDeviceLister(IFileSystem fileSystem)
{
    private const string Indent = "  ";

    /// <summary>Returns the lines to print; never throws for unreachable devices.</summary>
    public IReadOnlyList<string> Describe()
    {
        List<FileSystemEntry> devices;
        try
        {
            devices = Directories(DevicePath.Prefix);
        }
        catch (Exception ex) when (IsAccessError(ex))
        {
            return [$"Connected devices could not be listed: {ex.Message}"];
        }

        if (devices.Count == 0)
        {
            return ["No connected devices found. Connect the phone via USB, unlock it and allow file transfer."];
        }

        var lines = new List<string> { "Connected devices (paste a path into config.json and append the folder, e.g. /DCIM):" };
        foreach (FileSystemEntry device in devices)
        {
            lines.AddRange(DescribeDevice(device));
        }

        return lines;
    }

    private IEnumerable<string> DescribeDevice(FileSystemEntry device)
    {
        List<FileSystemEntry> storages;
        try
        {
            storages = Directories(device.FullPath);
        }
        catch (Exception ex) when (IsAccessError(ex))
        {
            return [$"{Indent}{device.FullPath}  (not readable: {ex.Message})"];
        }

        if (storages.Count == 0)
        {
            return [$"{Indent}{device.FullPath}  (no storage visible: unlock the phone and allow file transfer)"];
        }

        return storages.Select(storage => Indent + storage.FullPath);
    }

    private List<FileSystemEntry> Directories(string path) =>
        fileSystem.EnumerateEntries(path)
            .Where(e => e.IsDirectory)
            .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static bool IsAccessError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or SecurityException;
}
