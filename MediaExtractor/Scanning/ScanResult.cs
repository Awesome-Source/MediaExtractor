using MediaExtractor.Infrastructure;

namespace MediaExtractor.Scanning;

/// <summary>The outcome of scanning one directory tree.</summary>
public sealed class ScanResult
{
    public List<ScannedFile> Files { get; } = [];

    /// <summary>Directories that could not be listed.</summary>
    public List<PathIssue> InaccessiblePaths { get; } = [];

    /// <summary>Symbolic links and junctions to directories that were not followed.</summary>
    public List<string> SkippedLinks { get; } = [];

    /// <summary>Number of files skipped because they match an exclude pattern.</summary>
    public int ExcludedCount { get; set; }

    public long TotalSize => Files.Sum(f => f.Size);
}
