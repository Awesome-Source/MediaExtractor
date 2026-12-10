namespace MediaExtractor.State;

/// <summary>The content of known_files.json.</summary>
public sealed class KnownFilesDocument
{
    public int SchemaVersion { get; set; } = StateFiles.SchemaVersion;

    /// <summary>Start time of the last complete run; null if there has been none.</summary>
    public DateTime? LastRunUtc { get; set; }

    public List<KnownFileEntry> Files { get; set; } = [];
}
