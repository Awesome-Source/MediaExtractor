using System.Text.Json.Serialization;
using MediaExtractor.Copying;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Reporting;

/// <summary>Everything the summary and the machine-readable report contain.</summary>
public sealed class RunReport
{
    public DateTime StartedUtc { get; set; }

    public DateTime FinishedUtc { get; set; }

    public TimeSpan TotalDuration { get; set; }

    public bool DryRun { get; set; }

    public bool Interrupted { get; set; }

    /// <summary>The cutoff (last_run_utc at the start of the run); null means every unknown file is new.</summary>
    public DateTime? CutoffUtc { get; set; }

    /// <summary>The last_run_utc after this run (unchanged if interrupted; the would-be value in a dry run).</summary>
    public DateTime? LastRunUtc { get; set; }

    public bool LastRunUpdated { get; set; }

    /// <summary>The latest last-write time among scanned source files; null if no file was scanned.</summary>
    public DateTime? NewestScannedFileUtc { get; set; }

    /// <summary>The latest last-write time among the entries of known_files.json at the start of the run; null if it has none.</summary>
    public DateTime? NewestKnownFileUtc { get; set; }

    public int ExitCode { get; set; }

    public List<StepTiming> Steps { get; set; } = [];

    public List<SourceSummary> Sources { get; set; } = [];

    public List<TargetSummary> Targets { get; set; } = [];

    public ReportCounts Counts { get; set; } = new();

    public List<string> Warnings { get; set; } = [];

    public List<MissingSource> MissingSources { get; set; } = [];

    public List<PathIssue> InaccessiblePaths { get; set; } = [];

    public List<string> SkippedLinks { get; set; } = [];

    /// <summary>Every copy action of the plan (also in a dry run); the target path is the one before collision handling.</summary>
    public List<PlannedCopy> PlannedCopies { get; set; } = [];

    public List<ChangedFile> ChangedFiles { get; set; } = [];

    public List<CopyFailure> CopyFailures { get; set; } = [];

    public List<NameCollision> NameCollisions { get; set; } = [];

    public List<DuplicateFile> DuplicatesWithinRun { get; set; } = [];

    /// <summary>True if anything happened that makes the exit code 1.</summary>
    [JsonIgnore]
    public bool HasWarnings =>
        Interrupted
        || Warnings.Count > 0
        || MissingSources.Count > 0
        || InaccessiblePaths.Count > 0
        || CopyFailures.Count > 0
        || NameCollisions.Count > 0;
}
