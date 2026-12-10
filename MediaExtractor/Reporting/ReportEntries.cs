namespace MediaExtractor.Reporting;

// Small record types that make up a RunReport.

/// <summary>Files scanned in one source directory.</summary>
public sealed record SourceSummary(string Name, string Path, int FileCount, long TotalSize, int ExcludedCount);

/// <summary>A configured source directory that could not be used.</summary>
public sealed record MissingSource(string Name, string Path, string Reason);

/// <summary>Files copied (or, in a dry run, to be copied) into one target directory.</summary>
public sealed record TargetSummary(string Target, string Directory, int FileCount, long TotalSize, IReadOnlyList<ExtensionCount> ByExtension);

/// <summary>Number and size of files with one extension.</summary>
public sealed record ExtensionCount(string Extension, int Count, long TotalSize);

/// <summary>
/// A planned copy action: the target name (added_new, added_old or changed), the source and the planned
/// target path, plus what explains the classification: the file's metadata, the reason in words and
/// the known entries with the same file name (only non-empty for "changed").
/// </summary>
public sealed record PlannedCopy(
    string Target,
    string SourcePath,
    string TargetPath,
    FileMetadata Metadata,
    string Reason,
    IReadOnlyList<FileMetadata> KnownFilesWithSameName);

/// <summary>The metadata a file is classified by.</summary>
public sealed record FileMetadata(string FileName, long Size, DateTime? CreatedUtc, DateTime ModifiedUtc, string Sha256);

/// <summary>A file copied to the "changed" target.</summary>
public sealed record ChangedFile(string SourcePath, string TargetPath);

/// <summary>A file whose copy or verification failed.</summary>
public sealed record CopyFailure(string SourcePath, string? TargetPath, string Error);
