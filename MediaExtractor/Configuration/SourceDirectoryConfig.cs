namespace MediaExtractor.Configuration;

/// <summary>One entry of source_directories in config.json.</summary>
public sealed class SourceDirectoryConfig
{
    public string? Name { get; set; }

    public string? Path { get; set; }
}
