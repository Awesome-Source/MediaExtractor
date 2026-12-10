namespace MediaExtractor.Scanning;

/// <summary>A file found while scanning a directory, with its metadata.</summary>
/// <param name="SourceName">The source label (used as sub-folder in the target directories).</param>
/// <param name="RootPath">The scanned root directory.</param>
/// <param name="RelativePath">Path relative to <paramref name="RootPath"/>, with native separators.</param>
public sealed record ScannedFile(
    string SourceName,
    string RootPath,
    string FullPath,
    string RelativePath,
    long Size,
    DateTime? CreatedUtc,
    DateTime ModifiedUtc)
{
    public string FileName => Path.GetFileName(FullPath);

    /// <summary>Lower-case extension including the dot; empty for files without extension.</summary>
    public string Extension => Path.GetExtension(FullPath).ToLowerInvariant();
}
