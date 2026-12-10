using MediaExtractor.Configuration;
using MediaExtractor.Infrastructure;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class ConfigLoaderTests
{
    private static readonly string AppDataRoot = TestPaths.Combine("appdata");
    private static readonly AppDataPaths AppData = new(AppDataRoot);

    [TestMethod]
    public void ValidConfig_ResolvesRelativePathsAgainstAppData()
    {
        ResolvedConfig config = ConfigLoader.Resolve(ValidConfig(), "phone", AppData);

        string processing = Path.Combine(AppDataRoot, "out");
        Assert.AreEqual("phone", config.ProfileName);
        Assert.AreEqual(processing, config.ProcessingDirectory);
        Assert.AreEqual(Path.Combine(AppDataRoot, "src", "phone"), config.Sources[0].Path);
        Assert.AreEqual(100, config.ProgressInterval);
        Assert.IsTrue(config.RegisterCopiedFiles);
    }

    [TestMethod]
    public void ProcessingDirectory_ContainsTheFixedFolders()
    {
        ResolvedConfig config = ConfigLoader.Resolve(ValidConfig(), "phone", AppData);

        string processing = Path.Combine(AppDataRoot, "out");
        Assert.AreEqual(Path.Combine(processing, "ignore"), config.IgnoreDirectory);
        Assert.AreEqual(Path.Combine(processing, "added_new"), config.Targets.AddedNew);
        Assert.AreEqual(Path.Combine(processing, "added_old"), config.Targets.AddedOld);
        Assert.AreEqual(Path.Combine(processing, "changed"), config.Targets.Changed);
        Assert.AreEqual(Path.Combine(processing, "reports"), config.ReportDirectory);
    }

    [TestMethod]
    public void StatePaths_LieInTheProfileFolder()
    {
        ResolvedConfig config = ConfigLoader.Resolve(ValidConfig(), "PHONE", AppData);

        string profileDirectory = Path.Combine(AppDataRoot, "profiles", "phone");
        Assert.AreEqual(Path.Combine(profileDirectory, "known_files.json"), config.State.KnownPath);
        Assert.AreEqual(Path.Combine(profileDirectory, "ignored_files.json"), config.State.IgnoredPath);
        Assert.AreEqual(Path.Combine(profileDirectory, "backup"), config.State.BackupDirectory);
    }

    [TestMethod]
    public void SelectsTheRequestedProfile()
    {
        AppConfig config = ValidConfig();
        config.Profiles!.Add(Profile("laptop", "src/laptop", "out-laptop"));

        ResolvedConfig resolved = ConfigLoader.Resolve(config, "laptop", AppData);

        Assert.AreEqual("laptop", resolved.ProfileName);
        Assert.AreEqual(Path.Combine(AppDataRoot, "out-laptop"), resolved.ProcessingDirectory);
    }

    [TestMethod]
    public void UnknownProfile_ListsAvailableProfiles()
    {
        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(ValidConfig(), "tablet", AppData));

        Assert.IsTrue(ex.Message.Contains("tablet", StringComparison.Ordinal), ex.Message);
        Assert.IsTrue(ex.Message.Contains("phone", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void DuplicateProfileNames_AreRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles!.Add(Profile("PHONE", "src/other", "out-other"));

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("more than once", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void UnsafeProfileName_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].Name = "../phone";

        Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "../phone", AppData));
    }

    [TestMethod]
    public void NoProfiles_AreRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles = [];

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("profiles", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void DuplicateSourceNames_AreRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].SourceDirectories!.Add(new SourceDirectoryConfig { Name = "PHONE", Path = "src/other" });

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("more than once", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void UnsafeSourceName_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].SourceDirectories![0].Name = "phone/dcim";

        Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));
    }

    [TestMethod]
    public void ProcessingDirectoryInsideSource_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].ProcessingDirectory = "src/phone/out";

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("processing_directory", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void SourceInsideProcessingDirectory_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].SourceDirectories![0].Path = "out/ignore/phone";

        Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));
    }

    [TestMethod]
    public void ProfileFolderInsideSource_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].SourceDirectories![0].Path = AppDataRoot;

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("profile directory", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void MissingProcessingDirectory_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.Profiles![0].ProcessingDirectory = null;

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("processing_directory", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void OldSchemaVersion_IsRejected()
    {
        AppConfig config = ValidConfig();
        config.SchemaVersion = 1;

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => ConfigLoader.Resolve(config, "phone", AppData));

        Assert.IsTrue(ex.Message.Contains("schema_version", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void MissingConfigFile_NamesTheFile()
    {
        var loader = new ConfigLoader(new InMemoryFileSystem(), AppData);

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => loader.Load("phone"));

        Assert.IsTrue(ex.Message.Contains(ConfigLoader.FileName, StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void InvalidJson_ReportsLine()
    {
        var fileSystem = new InMemoryFileSystem();
        fileSystem.WriteAllText(AppData.ConfigPath, "{\n  \"schema_version\": 2,\n  \"profiles\": oops\n}");

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => new ConfigLoader(fileSystem, AppData).Load("phone"));

        Assert.IsTrue(ex.Message.Contains("line 3", StringComparison.Ordinal), ex.Message);
    }

    private static AppConfig ValidConfig() => new()
    {
        SchemaVersion = ConfigLoader.SupportedSchemaVersion,
        Profiles = [Profile("phone", "src/phone", "out")],
    };

    private static ProfileConfig Profile(string name, string sourcePath, string processingDirectory) => new()
    {
        Name = name,
        SourceDirectories = [new SourceDirectoryConfig { Name = "phone", Path = sourcePath }],
        ProcessingDirectory = processingDirectory,
    };
}
