namespace MediaExtractor.State;

/// <summary>The content of ignored_files.json.</summary>
public sealed class IgnoredFilesDocument
{
    public int SchemaVersion { get; set; } = StateFiles.SchemaVersion;

    public List<IgnoredFileEntry> Files { get; set; } = [];
}
