namespace MediaExtractor.Configuration;

/// <summary>The config.json and profile entries written by the init command.</summary>
public static class ConfigTemplate
{
    /// <summary>A new config.json whose only profile is <paramref name="profileName"/>.</summary>
    public static AppConfig Create(string profileName) => new()
    {
        SchemaVersion = ConfigLoader.SupportedSchemaVersion,
        ProgressInterval = 100,
        Profiles = [CreateProfile(profileName)],
    };

    /// <summary>A template profile named <paramref name="name"/>, to be edited by the user.</summary>
    public static ProfileConfig CreateProfile(string name) => new()
    {
        Name = name,
        SourceDirectories =
        [
            new SourceDirectoryConfig { Name = "dcim", Path = "D:/PhoneMount/DCIM" },
            new SourceDirectoryConfig { Name = "whatsapp", Path = "D:/PhoneMount/Android/media/com.whatsapp/WhatsApp/Media" },
        ],
        ProcessingDirectory = $"D:/MediaExtractor/{name}",
        ExcludePatterns = ["**/.thumbnails/**", "**/.trashed-*", "**/.nomedia", "**/Thumbs.db", "**/desktop.ini"],
        RegisterCopiedFiles = true,
    };
}
