using MediaExtractor.State;

namespace MediaExtractor.Configuration;

/// <summary>The validated configuration of one profile with all paths resolved to absolute paths.</summary>
public sealed class ResolvedConfig
{
    public required string ProfileName { get; init; }

    public required IReadOnlyList<ResolvedSource> Sources { get; init; }

    public required string ProcessingDirectory { get; init; }

    public required string IgnoreDirectory { get; init; }

    public required TargetDirectories Targets { get; init; }

    public required string ReportDirectory { get; init; }

    public required ProfileStatePaths State { get; init; }

    public required IReadOnlyList<string> ExcludePatterns { get; init; }

    public required int ProgressInterval { get; init; }

    public required bool RegisterCopiedFiles { get; init; }

    /// <summary>All directories the program writes into (created at startup if missing).</summary>
    public IEnumerable<string> OutputDirectories =>
        [IgnoreDirectory, Targets.AddedNew, Targets.AddedOld, Targets.Changed, ReportDirectory, State.BackupDirectory];
}
