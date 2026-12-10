namespace MediaExtractor.Infrastructure;

/// <summary>A file or directory returned by <see cref="IFileSystem.EnumerateEntries"/>.</summary>
/// <param name="IsLink">True for directories that are symbolic links or junctions (never followed).</param>
/// <param name="CreationTimeUtc">Null when the file system does not provide a creation time.</param>
public sealed record FileSystemEntry(
    string FullPath,
    string Name,
    bool IsDirectory,
    bool IsLink,
    long Length,
    DateTime? CreationTimeUtc,
    DateTime LastWriteTimeUtc);
