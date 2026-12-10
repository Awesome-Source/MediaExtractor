using MediaExtractor.Devices;
using MediaExtractor.Infrastructure;
using MediaExtractor.State;

namespace MediaExtractor.Configuration;

/// <summary>
/// Reads config.json from the application data folder, validates it and resolves the paths of
/// one profile. Relative paths are resolved against the application data folder.
/// </summary>
public sealed class ConfigLoader(IFileSystem fileSystem, AppDataPaths appData)
{
    public const string FileName = "config.json";
    public const int SupportedSchemaVersion = 2;

    private const int DefaultProgressInterval = 100;

    /// <summary>Reads config.json and resolves the profile named <paramref name="profileName"/>.</summary>
    public ResolvedConfig Load(string profileName) => Resolve(Read(), profileName, appData);

    /// <summary>
    /// Reads config.json, checks the schema version and the profile names, and returns the raw
    /// content so it can be edited (e.g. to append a profile).
    /// </summary>
    public AppConfig LoadValidated()
    {
        AppConfig config = Read();
        var errors = new List<string>();
        CheckSchemaVersion(config, errors);
        ValidateProfileNames(config.Profiles, errors);
        ThrowIfInvalid(errors);
        return config;
    }

    public static ResolvedConfig Resolve(AppConfig config, string profileName, AppDataPaths appData)
    {
        var errors = new List<string>();
        CheckSchemaVersion(config, errors);

        int progressInterval = config.ProgressInterval ?? DefaultProgressInterval;
        if (progressInterval < 1)
        {
            errors.Add("progress_interval must be at least 1.");
        }

        List<string> names = ValidateProfileNames(config.Profiles, errors);
        ThrowIfInvalid(errors);

        int index = config.Profiles!.FindIndex(p => string.Equals(p.Name, profileName, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            throw new FatalException($"Profile '{profileName}' is not defined in {FileName}. Available profiles: {string.Join(", ", names)}.");
        }

        ProfileConfig profile = config.Profiles[index];
        string position = $"profiles[{index}]";
        List<ResolvedSource> sources = ResolveSources(profile.SourceDirectories, position, appData.Root, errors);
        string processingDirectory = string.Empty;
        if (string.IsNullOrWhiteSpace(profile.ProcessingDirectory))
        {
            errors.Add($"{position}: processing_directory is missing.");
        }
        else if (DevicePath.IsDevicePath(profile.ProcessingDirectory))
        {
            errors.Add($"{position}: processing_directory must be a local directory, not a device path ({DevicePath.Prefix}).");
        }
        else
        {
            processingDirectory = PathHelper.Resolve(profile.ProcessingDirectory, appData.Root);
        }

        ProfileStatePaths state = appData.ForProfile(profile.Name!);
        if (errors.Count == 0)
        {
            errors.AddRange(PathOverlapChecker.FindViolations(sources, processingDirectory, state.Directory));
        }

        ThrowIfInvalid(errors);
        return new ResolvedConfig
        {
            ProfileName = profile.Name!,
            Sources = sources,
            ProcessingDirectory = processingDirectory,
            IgnoreDirectory = ProcessingLayout.IgnoreDirectory(processingDirectory),
            Targets = ProcessingLayout.Targets(processingDirectory),
            ReportDirectory = ProcessingLayout.ReportDirectory(processingDirectory),
            State = state,
            ExcludePatterns = (profile.ExcludePatterns ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).ToList(),
            ProgressInterval = progressInterval,
            RegisterCopiedFiles = profile.RegisterCopiedFiles ?? true,
        };
    }

    private AppConfig Read() => JsonFileReader.Read<AppConfig>(fileSystem, appData.ConfigPath);

    private static void CheckSchemaVersion(AppConfig config, List<string> errors)
    {
        if (config.SchemaVersion != SupportedSchemaVersion)
        {
            errors.Add($"schema_version must be {SupportedSchemaVersion} (found {config.SchemaVersion}).");
        }
    }

    /// <summary>Checks that every profile has a unique, folder-safe name and returns the valid names.</summary>
    private static List<string> ValidateProfileNames(List<ProfileConfig>? profiles, List<string> errors)
    {
        var names = new List<string>();
        if (profiles is null || profiles.Count == 0)
        {
            errors.Add("profiles must contain at least one entry.");
            return names;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < profiles.Count; i++)
        {
            string? name = profiles[i].Name;
            if (!SafeName.IsValid(name))
            {
                errors.Add($"profiles[{i}]: name '{name}' must be {SafeName.Description}.");
                continue;
            }

            if (!seen.Add(name!))
            {
                errors.Add($"profiles[{i}]: name '{name}' is used more than once (names are compared case-insensitively).");
                continue;
            }

            names.Add(name!);
        }

        return names;
    }

    private static List<ResolvedSource> ResolveSources(List<SourceDirectoryConfig>? configured, string profilePosition, string baseDirectory, List<string> errors)
    {
        var sources = new List<ResolvedSource>();
        if (configured is null || configured.Count == 0)
        {
            errors.Add($"{profilePosition}: source_directories must contain at least one entry.");
            return sources;
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < configured.Count; i++)
        {
            string? name = configured[i].Name;
            string? path = configured[i].Path;
            string position = $"{profilePosition}.source_directories[{i}]";

            if (!SafeName.IsValid(name))
            {
                errors.Add($"{position}: name '{name}' must be {SafeName.Description}.");
                continue;
            }

            if (!names.Add(name!))
            {
                errors.Add($"{position}: name '{name}' is used more than once (names are compared case-insensitively).");
                continue;
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                errors.Add($"{position}: path is missing.");
                continue;
            }

            if (ResolveSourcePath(path, baseDirectory, position, errors) is { } resolved)
            {
                sources.Add(new ResolvedSource(name!, resolved));
            }
        }

        return sources;
    }

    /// <summary>
    /// Resolves a local path against <paramref name="baseDirectory"/> or normalizes a device path
    /// (mtp://). Returns null and records an error if the path cannot be used.
    /// </summary>
    private static string? ResolveSourcePath(string path, string baseDirectory, string position, List<string> errors)
    {
        if (!DevicePath.IsDevicePath(path))
        {
            return PathHelper.Resolve(path, baseDirectory);
        }

        if (!OperatingSystem.IsWindows())
        {
            errors.Add($"{position}: device paths ({DevicePath.Prefix}) are only supported on Windows.");
            return null;
        }

        string normalized = DevicePath.Normalize(path);
        if (DevicePath.Segments(normalized).Count == 0)
        {
            errors.Add($"{position}: path '{path}' must name a device after {DevicePath.Prefix}, e.g. {DevicePath.Prefix}My Phone/Internal shared storage/DCIM.");
            return null;
        }

        return normalized;
    }

    private static void ThrowIfInvalid(List<string> errors)
    {
        if (errors.Count > 0)
        {
            throw new FatalException($"{FileName} is invalid:{Environment.NewLine}" + string.Join(Environment.NewLine, errors.Select(e => "  - " + e)));
        }
    }
}
