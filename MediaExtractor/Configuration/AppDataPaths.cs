using MediaExtractor.Infrastructure;
using MediaExtractor.State;

namespace MediaExtractor.Configuration;

/// <summary>
/// The application data folder (%appdata%/MediaExtractor) holding config.json and one
/// state folder per profile below profiles/.
/// </summary>
public sealed class AppDataPaths(string root)
{
    public const string FolderName = "MediaExtractor";
    public const string ProfilesFolderName = "profiles";

    public string Root { get; } = root;

    public string ConfigPath => Path.Combine(Root, ConfigLoader.FileName);

    public string ProfilesDirectory => Path.Combine(Root, ProfilesFolderName);

    /// <summary>The application data folder of the current user.</summary>
    public static AppDataPaths FromEnvironment()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(appData))
        {
            throw new FatalException("The application data folder (%appdata%) could not be determined.");
        }

        return new AppDataPaths(Path.Combine(appData, FolderName));
    }

    public ProfileStatePaths ForProfile(string profileName) =>
        new(Path.Combine(ProfilesDirectory, profileName));
}
