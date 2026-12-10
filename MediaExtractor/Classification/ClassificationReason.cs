using MediaExtractor.Infrastructure;

namespace MediaExtractor.Classification;

/// <summary>Explains in words why <see cref="FileClassifier"/> put a file into its category.</summary>
public static class ClassificationReason
{
    private const string UnknownContent =
        "no known or ignored entry with the same name, size and modification time; hash not in known or ignored files";

    public static string Describe(FileCategory category, DateTime? cutoffUtc) => category switch
    {
        FileCategory.Ignored => "hash or metadata in ignored files",
        FileCategory.Known => "hash or metadata in known files",
        FileCategory.Changed => $"{UnknownContent}; file name matches a known file",
        FileCategory.New when cutoffUtc is null => $"{UnknownContent}; file name not known; no cutoff (first run)",
        FileCategory.New => $"{UnknownContent}; file name not known; modified after the cutoff {DisplayFormat.Timestamp(cutoffUtc)}",
        FileCategory.Old => $"{UnknownContent}; file name not known; modified at or before the cutoff {DisplayFormat.Timestamp(cutoffUtc)}",
        _ => category.ToString(),
    };
}
