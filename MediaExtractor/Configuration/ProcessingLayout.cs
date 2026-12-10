namespace MediaExtractor.Configuration;

/// <summary>The fixed folders the program creates below a profile's processing_directory.</summary>
public static class ProcessingLayout
{
    public const string IgnoreFolder = "ignore";
    public const string AddedNewFolder = "added_new";
    public const string AddedOldFolder = "added_old";
    public const string ChangedFolder = "changed";
    public const string ReportsFolder = "reports";

    public static string IgnoreDirectory(string processingDirectory) => Path.Combine(processingDirectory, IgnoreFolder);

    public static string ReportDirectory(string processingDirectory) => Path.Combine(processingDirectory, ReportsFolder);

    public static TargetDirectories Targets(string processingDirectory) => new(
        Path.Combine(processingDirectory, AddedNewFolder),
        Path.Combine(processingDirectory, AddedOldFolder),
        Path.Combine(processingDirectory, ChangedFolder));
}
