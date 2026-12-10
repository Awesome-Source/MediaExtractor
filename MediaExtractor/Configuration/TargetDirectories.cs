using MediaExtractor.Classification;

namespace MediaExtractor.Configuration;

/// <summary>The three target directories and the mapping from file category to target.</summary>
public sealed record TargetDirectories(string AddedNew, string AddedOld, string Changed)
{
    public static IReadOnlyList<FileCategory> CopiedCategories { get; } = [FileCategory.New, FileCategory.Old, FileCategory.Changed];

    public string For(FileCategory category) => category switch
    {
        FileCategory.New => AddedNew,
        FileCategory.Old => AddedOld,
        FileCategory.Changed => Changed,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Only new, old and changed files have a target directory."),
    };

    /// <summary>The folder name of the target for a category below processing_directory, e.g. "added_new".</summary>
    public static string ConfigName(FileCategory category) => category switch
    {
        FileCategory.New => ProcessingLayout.AddedNewFolder,
        FileCategory.Old => ProcessingLayout.AddedOldFolder,
        FileCategory.Changed => ProcessingLayout.ChangedFolder,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Only new, old and changed files have a target directory."),
    };
}
