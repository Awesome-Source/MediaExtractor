using System.Runtime.Versioning;
using System.Text;
using MediaExtractor.Infrastructure;
using IComStream = System.Runtime.InteropServices.ComTypes.IStream;

namespace MediaExtractor.Devices;

/// <summary>
/// Read-only <see cref="IFileSystem"/> for <c>mtp://</c> paths: phones and other portable devices
/// that Windows Explorer shows below "This PC" without a drive letter. It browses the Windows
/// Shell namespace. Every write operation throws, so a device is never modified.
/// </summary>
/// <remarks>
/// All shell work runs on one <see cref="ShellThread"/> (STA), which the device shell components
/// require. Every listed item is cached by path, so a file is opened without walking the tree
/// again. The cache is only touched on the shell thread. Shell errors surface as <see cref="IOException"/>.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class DeviceFileSystem : IFileSystem
{
    private readonly ShellThread shell = new();
    private readonly Dictionary<string, IShellItem2> items = new(StringComparer.OrdinalIgnoreCase);
    private IShellItem2? computerFolder;

    public bool FileExists(string path) => TryRead(path) is { IsDirectory: false };

    public bool DirectoryExists(string path) => TryRead(path) is { IsDirectory: true };

    public Stream OpenRead(string path) => OnShellThread(() =>
    {
        IShellItem2 item = Resolve(path);
        var stream = (IComStream)ShellNative.BindToHandler(item, ShellNative.BhidStream, ShellNative.IidStream);
        return (Stream)new ComReadStream(stream, shell);
    });

    public string ReadAllText(string path)
    {
        using Stream stream = OpenRead(path);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    public IReadOnlyList<FileSystemEntry> EnumerateEntries(string directory) => OnShellThread(() =>
    {
        string normalized = DevicePath.Normalize(directory);
        return (IReadOnlyList<FileSystemEntry>)ListChildren(Resolve(normalized), normalized);
    });

    public void CreateDirectory(string path) => throw NotSupported(path);

    public Stream CreateNew(string path) => throw NotSupported(path);

    public void CopyNoOverwrite(string sourcePath, string destinationPath) => throw NotSupported(sourcePath);

    public void Replace(string sourcePath, string destinationPath) => throw NotSupported(sourcePath);

    public void SetCreationTimeUtc(string path, DateTime creationTimeUtc) => throw NotSupported(path);

    public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) => throw NotSupported(path);

    /// <summary>Returns the item's metadata, or null if it does not exist or cannot be reached.</summary>
    private ShellItemInfo? TryRead(string path)
    {
        try
        {
            return OnShellThread(() => ShellItemReader.Read(Resolve(path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Returns the cached item at <paramref name="path"/>, listing folders from "This PC" downwards
    /// as needed. The cache owns the returned item: callers must not release it.
    /// </summary>
    private IShellItem2 Resolve(string path)
    {
        string normalized = DevicePath.Normalize(path);
        if (items.TryGetValue(normalized, out IShellItem2? cached))
        {
            return cached;
        }

        string currentPath = DevicePath.Prefix;
        IShellItem2 current = computerFolder ??= ShellNative.GetComputerFolder();
        foreach (string segment in DevicePath.Segments(normalized))
        {
            string childPath = DevicePath.Combine(currentPath, segment);
            if (!items.TryGetValue(childPath, out IShellItem2? child))
            {
                ListChildren(current, currentPath);
                if (!items.TryGetValue(childPath, out child))
                {
                    throw new DirectoryNotFoundException($"'{normalized}' was not found: '{segment}' does not exist in '{currentPath}'.");
                }
            }

            current = child;
            currentPath = childPath;
        }

        return current;
    }

    /// <summary>
    /// Lists the children of a folder and caches them. Below the root (This PC) only portable
    /// devices are kept: drives, known folders and network locations are file-system items.
    /// </summary>
    private List<FileSystemEntry> ListChildren(IShellItem2 folder, string folderPath)
    {
        bool isRoot = DevicePath.Segments(folderPath).Count == 0;
        List<IShellItem2> children = ShellItemReader.EnumerateChildren(folder);
        var entries = new List<FileSystemEntry>();
        int next = 0;
        try
        {
            for (; next < children.Count; next++)
            {
                IShellItem2 child = children[next];
                ShellItemInfo info = ShellItemReader.Read(child);
                if (isRoot && (!info.IsDirectory || info.IsFileSystem))
                {
                    ShellNative.Release(child);
                    continue;
                }

                string fullPath = DevicePath.Combine(folderPath, info.Name);
                Cache(fullPath, child);
                entries.Add(new FileSystemEntry(fullPath, info.Name, info.IsDirectory, IsLink: false, info.Size, info.CreatedUtc, info.ModifiedUtc));
            }
        }
        catch
        {
            // Release the children that were not cached yet.
            for (int i = next; i < children.Count; i++)
            {
                ShellNative.Release(children[i]);
            }

            throw;
        }

        return entries;
    }

    private void Cache(string path, IShellItem2 item)
    {
        if (items.Remove(path, out IShellItem2? previous))
        {
            ShellNative.Release(previous);
        }

        items[path] = item;
    }

    /// <summary>Runs <paramref name="action"/> on the shell thread and turns shell errors into <see cref="IOException"/>.</summary>
    private T OnShellThread<T>(Func<T> action) => shell.Invoke(() =>
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ShellErrors.IsShellError(ex))
        {
            throw ShellErrors.ToIOException(ex);
        }
    });

    private static NotSupportedException NotSupported(string path) =>
        new($"'{path}': only reading is supported for device paths ({DevicePath.Prefix}).");
}
