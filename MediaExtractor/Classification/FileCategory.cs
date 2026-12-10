namespace MediaExtractor.Classification;

/// <summary>The result of classifying a source file.</summary>
public enum FileCategory
{
    /// <summary>Content is in the ignored list: skipped.</summary>
    Ignored,

    /// <summary>Content is in the known list: skipped.</summary>
    Known,

    /// <summary>Unknown content, but the file name matches a known file: copied to "changed".</summary>
    Changed,

    /// <summary>Unknown content, modified after the cutoff (or no cutoff yet): copied to "added_new".</summary>
    New,

    /// <summary>Unknown content, modified at or before the cutoff: copied to "added_old".</summary>
    Old,
}
