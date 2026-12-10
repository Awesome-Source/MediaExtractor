namespace MediaExtractor.Configuration;

/// <summary>The raw content of config.json, as deserialized. Validated and resolved by <see cref="ConfigLoader"/>.</summary>
public sealed class AppConfig
{
    public int SchemaVersion { get; set; }

    public int? ProgressInterval { get; set; }

    public List<ProfileConfig>? Profiles { get; set; }
}
