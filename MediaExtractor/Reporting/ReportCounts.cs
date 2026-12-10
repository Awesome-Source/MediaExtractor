namespace MediaExtractor.Reporting;

/// <summary>The counters of a run.</summary>
public sealed class ReportCounts
{
    public int FilesScanned { get; set; }

    public int KnownFiles { get; set; }

    public int IgnoredFiles { get; set; }

    /// <summary>Known and ignored files recognized by name, size and last-write time (not hashed).</summary>
    public int MatchedByMetadata { get; set; }

    public int IgnoreDirectoryFiles { get; set; }

    public int NewlyIgnored { get; set; }

    public int AlreadyPresent { get; set; }

    public int DuplicatesWithinRun { get; set; }

    public int HashFailures { get; set; }

    public int CopyFailed { get; set; }

    public int NameCollisions { get; set; }

    public int NotCopiedDueToInterruption { get; set; }

    public int RegisteredAsKnown { get; set; }
}
