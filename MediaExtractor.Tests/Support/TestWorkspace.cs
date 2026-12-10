using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediaExtractor.Commands;
using MediaExtractor.Configuration;
using MediaExtractor.Infrastructure;
using MediaExtractor.State;

namespace MediaExtractor.Tests.Support;

/// <summary>
/// A complete MediaExtractor setup in its own <see cref="InMemoryFileSystem"/>: an application data
/// folder with config.json and the state files of profile <see cref="ProfileName"/>, two source
/// directories ("phone" and "pc") and a processing directory holding the ignore, target and report folders.
/// The state starts with last_run_utc = <see cref="LastRun"/> and no known or ignored files.
/// </summary>
internal sealed class TestWorkspace
{
    public const string ProfileName = "test";

    public static readonly DateTime Now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime LastRun = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime NewDate = new(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc);
    public static readonly DateTime OldDate = new(2026, 10, 1, 8, 30, 0, DateTimeKind.Utc);

    public TestWorkspace()
    {
        FileSystem = new InMemoryFileSystem(Time);
        AppData = new AppDataPaths(Path.Combine(Root, "appdata"));
        FileSystem.CreateDirectory(AppData.ForProfile(ProfileName).Directory);
        FileSystem.CreateDirectory(PhoneSource);
        FileSystem.CreateDirectory(PcSource);
        Profile = new ProfileConfig
        {
            Name = ProfileName,
            SourceDirectories =
            [
                new SourceDirectoryConfig { Name = "phone", Path = PhoneSource },
                new SourceDirectoryConfig { Name = "pc", Path = PcSource },
            ],
            ProcessingDirectory = ProcessingDir,
            ExcludePatterns = ["**/.thumbnails/**", "**/Thumbs.db"],
            RegisterCopiedFiles = true,
        };
        Config = new AppConfig
        {
            SchemaVersion = ConfigLoader.SupportedSchemaVersion,
            ProgressInterval = 1,
            Profiles = [Profile],
        };
        SaveConfig();
        WriteKnown(new KnownFilesDocument { LastRunUtc = LastRun });
        WriteIgnored(new IgnoredFilesDocument());
    }

    public InMemoryFileSystem FileSystem { get; }

    /// <summary>A fixed virtual path; every workspace has its own in-memory file system.</summary>
    public string Root => TestPaths.Root;

    public AppDataPaths AppData { get; }

    public string PhoneSource => Path.Combine(Root, "sources", "phone");

    public string PcSource => Path.Combine(Root, "sources", "pc");

    public string ProcessingDir => Path.Combine(Root, "output");

    public string IgnoreDir => Path.Combine(ProcessingDir, ProcessingLayout.IgnoreFolder);

    public string AddedNew => Path.Combine(ProcessingDir, ProcessingLayout.AddedNewFolder);

    public string AddedOld => Path.Combine(ProcessingDir, ProcessingLayout.AddedOldFolder);

    public string Changed => Path.Combine(ProcessingDir, ProcessingLayout.ChangedFolder);

    public string ReportDir => Path.Combine(ProcessingDir, ProcessingLayout.ReportsFolder);

    public string BackupDir => AppData.ForProfile(ProfileName).BackupDirectory;

    public string KnownPath => AppData.ForProfile(ProfileName).KnownPath;

    public string IgnoredPath => AppData.ForProfile(ProfileName).IgnoredPath;

    public AppConfig Config { get; }

    public ProfileConfig Profile { get; }

    public FakeTimeProvider Time { get; } = new(Now);

    public CapturingOutput Output { get; } = new();

    public RecordingProgressSink Progress { get; } = new();

    public void SaveConfig() =>
        FileSystem.WriteAllText(AppData.ConfigPath, JsonSerializer.Serialize(Config, JsonDefaults.Options));

    public void WriteKnown(KnownFilesDocument document) =>
        FileSystem.WriteAllText(KnownPath, JsonSerializer.Serialize(document, JsonDefaults.Options));

    public void WriteIgnored(IgnoredFilesDocument document) =>
        FileSystem.WriteAllText(IgnoredPath, JsonSerializer.Serialize(document, JsonDefaults.Options));

    public KnownFilesDocument ReadKnown() =>
        JsonSerializer.Deserialize<KnownFilesDocument>(FileSystem.ReadAllText(KnownPath), JsonDefaults.Options)
        ?? throw new InvalidOperationException("known_files.json is empty.");

    public IgnoredFilesDocument ReadIgnored() =>
        JsonSerializer.Deserialize<IgnoredFilesDocument>(FileSystem.ReadAllText(IgnoredPath), JsonDefaults.Options)
        ?? throw new InvalidOperationException("ignored_files.json is empty.");

    /// <summary>Parses the single JSON report written by a run.</summary>
    public JsonElement ReadSingleReport()
    {
        IReadOnlyList<string> reports = FileSystem.GetFiles(ReportDir, "report_*.json");
        if (reports.Count != 1)
        {
            throw new InvalidOperationException($"Expected exactly one report, found {reports.Count}.");
        }

        using JsonDocument document = JsonDocument.Parse(FileSystem.ReadAllText(reports[0]));
        return document.RootElement.Clone();
    }

    public int Run(bool dryRun = false, CancellationToken cancellationToken = default) =>
        new RunCommand(FileSystem, Time, Output, Progress)
            .Execute(AppData, ProfileName, new RunOptions(dryRun, Parallelism: 1), cancellationToken);

    /// <summary>Creates a file (and its parent directories) below <paramref name="directory"/>.</summary>
    public string CreateFile(string directory, string relativePath, string content, DateTime modifiedUtc)
    {
        string path = Path.Combine(directory, relativePath);
        FileSystem.WriteAllText(path, content, modifiedUtc);
        return path;
    }

    /// <summary>All files below a directory (sorted); empty if the directory does not exist.</summary>
    public IReadOnlyList<string> FilesIn(string directory) =>
        FileSystem.GetFiles(directory, recursive: true);

    public static string Sha256(string content) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    public static KnownFileEntry KnownEntry(string content, string fileName) => new()
    {
        Sha256 = Sha256(content),
        FileName = fileName,
        Extension = Path.GetExtension(fileName).ToLowerInvariant(),
        Size = Encoding.UTF8.GetByteCount(content),
        ModifiedUtc = OldDate,
        FirstSeenUtc = LastRun,
    };

    public static IgnoredFileEntry IgnoredEntry(string content, string fileName) => new()
    {
        Sha256 = Sha256(content),
        FileName = fileName,
        Extension = Path.GetExtension(fileName).ToLowerInvariant(),
        Size = Encoding.UTF8.GetByteCount(content),
        ModifiedUtc = OldDate,
        AddedUtc = LastRun,
    };
}
