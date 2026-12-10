namespace MediaExtractor.Configuration;

/// <summary>One entry of profiles in config.json, as deserialized.</summary>
public sealed class ProfileConfig
{
    public string? Name { get; set; }

    public List<SourceDirectoryConfig>? SourceDirectories { get; set; }

    public string? ProcessingDirectory { get; set; }

    public List<string>? ExcludePatterns { get; set; }

    public bool? RegisterCopiedFiles { get; set; }
}
