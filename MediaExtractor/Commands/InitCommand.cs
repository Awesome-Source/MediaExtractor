using System.Text.Json;
using MediaExtractor.Configuration;
using MediaExtractor.Infrastructure;
using MediaExtractor.Reporting;
using MediaExtractor.State;

namespace MediaExtractor.Commands;

/// <summary>
/// The init command: adds a template profile to config.json in the application data folder
/// (creating config.json with it as the first profile if the file is missing) and creates empty
/// state files for that profile. Aborts if the profile already exists. Existing state files are
/// never overwritten; they are reported and left unchanged.
/// </summary>
public sealed class InitCommand(IFileSystem fileSystem, IOutput output)
{
    public int Execute(AppDataPaths appData, string profile)
    {
        if (!SafeName.IsValid(profile))
        {
            output.Error($"Profile name '{profile}' must be {SafeName.Description}.");
            return ExitCodes.Aborted;
        }

        bool skippedAny = false;
        bool configReady = fileSystem.FileExists(appData.ConfigPath)
            ? TryAppendProfile(appData, profile)
            : TryCreate(appData.Root, appData.ConfigPath, Serialize(ConfigTemplate.Create(profile)), ref skippedAny);
        if (!configReady)
        {
            return ExitCodes.Aborted;
        }

        ProfileStatePaths state = appData.ForProfile(profile);
        if (!TryCreate(state.Directory, state.KnownPath, Serialize(new KnownFilesDocument()), ref skippedAny)
            || !TryCreate(state.Directory, state.IgnoredPath, Serialize(new IgnoredFilesDocument()), ref skippedAny))
        {
            return ExitCodes.Aborted;
        }

        output.Info($"Next: edit profile '{profile}' in {appData.ConfigPath}, then run 'mediaextractor register {profile} <archive directory>'.");
        return skippedAny ? ExitCodes.CompletedWithWarnings : ExitCodes.Success;
    }

    /// <summary>Appends a template profile to the existing config.json. Returns false if that failed.</summary>
    private bool TryAppendProfile(AppDataPaths appData, string profile)
    {
        AppConfig config;
        try
        {
            config = new ConfigLoader(fileSystem, appData).LoadValidated();
        }
        catch (FatalException ex)
        {
            output.Error(ex.Message);
            output.Error($"Fix {appData.ConfigPath}, then run 'mediaextractor init {profile}' again.");
            return false;
        }

        if (config.Profiles!.Any(p => string.Equals(p.Name, profile, StringComparison.OrdinalIgnoreCase)))
        {
            output.Error($"Profile '{profile}' already exists in {appData.ConfigPath}.");
            return false;
        }

        config.Profiles!.Add(ConfigTemplate.CreateProfile(profile));
        try
        {
            new AtomicFileWriter(fileSystem).Write(appData.ConfigPath, Serialize(config));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            output.Error($"{appData.ConfigPath} could not be updated: {ex.Message}");
            return false;
        }

        output.Info($"Added profile '{profile}' to {appData.ConfigPath}");
        return true;
    }

    /// <summary>Creates the file unless it exists. Returns false if creating it failed.</summary>
    private bool TryCreate(string directory, string filePath, string content, ref bool skippedAny)
    {
        if (fileSystem.FileExists(filePath))
        {
            output.Warning($"{filePath} already exists and was left unchanged.");
            skippedAny = true;
            return true;
        }

        try
        {
            fileSystem.CreateDirectory(directory);
            fileSystem.WriteNewTextFile(filePath, content + Environment.NewLine);
            output.Info($"Created {filePath}");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            output.Error($"{filePath} could not be created: {ex.Message}");
            return false;
        }
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonDefaults.Options);
}
