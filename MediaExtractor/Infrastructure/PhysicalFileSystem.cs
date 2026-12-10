using System.Text;

namespace MediaExtractor.Infrastructure;

/// <summary><see cref="IFileSystem"/> implementation backed by the real file system.</summary>
public sealed class PhysicalFileSystem : IFileSystem
{
    private static readonly DateTime NoTimestamp = DateTime.FromFileTimeUtc(0);

    private static readonly EnumerationOptions SingleLevel = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = false,
        AttributesToSkip = 0,
        ReturnSpecialDirectories = false,
    };

    public bool FileExists(string path) => File.Exists(path);

    public bool DirectoryExists(string path) => Directory.Exists(path);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public Stream OpenRead(string path) => new FileStream(path, new FileStreamOptions
    {
        Mode = FileMode.Open,
        Access = FileAccess.Read,
        Share = FileShare.Read,
        BufferSize = 0,
        Options = FileOptions.SequentialScan,
    });

    public Stream CreateNew(string path) => new FileStream(path, new FileStreamOptions
    {
        Mode = FileMode.CreateNew,
        Access = FileAccess.Write,
        Share = FileShare.None,
        BufferSize = 0,
    });

    public void CopyNoOverwrite(string sourcePath, string destinationPath) =>
        File.Copy(sourcePath, destinationPath, overwrite: false);

    public void Replace(string sourcePath, string destinationPath) =>
        File.Replace(sourcePath, destinationPath, destinationBackupFileName: null);

    public string ReadAllText(string path)
    {
        using Stream stream = OpenRead(path);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    public IReadOnlyList<FileSystemEntry> EnumerateEntries(string directory) =>
        new DirectoryInfo(directory)
            .EnumerateFileSystemInfos("*", SingleLevel)
            .Select(ToEntry)
            .ToList();

    public void SetCreationTimeUtc(string path, DateTime creationTimeUtc) =>
        File.SetCreationTimeUtc(path, creationTimeUtc);

    public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) =>
        File.SetLastWriteTimeUtc(path, lastWriteTimeUtc);

    private static FileSystemEntry ToEntry(FileSystemInfo info)
    {
        bool isDirectory = info is DirectoryInfo;
        bool isLink = isDirectory && info.Attributes.HasFlag(FileAttributes.ReparsePoint) && IsLink(info);
        long length = info is FileInfo file ? file.Length : 0;
        DateTime created = info.CreationTimeUtc;
        DateTime? creationTime = created == NoTimestamp || created == default ? null : created;
        return new FileSystemEntry(info.FullName, info.Name, isDirectory, isLink, length, creationTime, info.LastWriteTimeUtc);
    }

    /// <summary>
    /// Symbolic links and junctions have a link target; other reparse points
    /// (e.g. cloud placeholder folders) do not and are treated as normal directories.
    /// </summary>
    private static bool IsLink(FileSystemInfo info)
    {
        try
        {
            return info.LinkTarget is not null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }
}
