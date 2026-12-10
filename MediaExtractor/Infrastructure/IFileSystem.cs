namespace MediaExtractor.Infrastructure;

/// <summary>
/// The file system operations MediaExtractor needs. There is deliberately no delete, move
/// or overwrite operation; <see cref="Replace"/> is used only for the program's own state files and config.json.
/// </summary>
public interface IFileSystem
{
    bool FileExists(string path);

    bool DirectoryExists(string path);

    void CreateDirectory(string path);

    /// <summary>Opens an existing file read-only, allowing other readers (FileShare.Read).</summary>
    Stream OpenRead(string path);

    /// <summary>Creates a new file for writing. Fails if the file already exists (FileMode.CreateNew).</summary>
    Stream CreateNew(string path);

    /// <summary>Copies a file. Fails if the destination already exists.</summary>
    void CopyNoOverwrite(string sourcePath, string destinationPath);

    /// <summary>Atomically replaces <paramref name="destinationPath"/> with <paramref name="sourcePath"/> (File.Replace).</summary>
    void Replace(string sourcePath, string destinationPath);

    string ReadAllText(string path);

    /// <summary>Lists the direct children of a directory (no recursion, hidden and system entries included).</summary>
    IReadOnlyList<FileSystemEntry> EnumerateEntries(string directory);

    void SetCreationTimeUtc(string path, DateTime creationTimeUtc);

    void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc);
}
