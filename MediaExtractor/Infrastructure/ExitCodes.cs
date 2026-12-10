namespace MediaExtractor.Infrastructure;

/// <summary>Process exit codes.</summary>
public static class ExitCodes
{
    /// <summary>Success, no warnings.</summary>
    public const int Success = 0;

    /// <summary>Completed with warnings or errors (missing source, inaccessible files, copy failures, interruption).</summary>
    public const int CompletedWithWarnings = 1;

    /// <summary>Aborted (invalid config, missing state file, backup failed, overlap rule violated).</summary>
    public const int Aborted = 2;
}
