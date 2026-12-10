namespace MediaExtractor.Copying;

/// <summary>The classified source files: what to copy, what was skipped and why.</summary>
public sealed class CopyPlan
{
    /// <summary>Unknown files to copy, in scan order (first occurrence of each content only).</summary>
    public List<CopyJob> Jobs { get; } = [];

    public List<DuplicateFile> Duplicates { get; } = [];

    public int KnownCount { get; set; }

    public int IgnoredCount { get; set; }
}
