using System.Text.Json;
using MediaExtractor.Commands;
using MediaExtractor.Configuration;
using MediaExtractor.Infrastructure;
using MediaExtractor.State;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class InitCommandTests
{
    private static readonly AppDataPaths AppData = new(TestPaths.Combine("appdata"));

    private readonly InMemoryFileSystem fileSystem = new();

    [TestMethod]
    public void Init_WithoutConfig_CreatesConfigWithProfileAndEmptyState()
    {
        int exitCode = new InitCommand(fileSystem, new CapturingOutput()).Execute(AppData, "phone");

        Assert.AreEqual(ExitCodes.Success, exitCode);
        AppConfig raw = new ConfigLoader(fileSystem, AppData).LoadValidated();
        Assert.HasCount(1, raw.Profiles!);
        ResolvedConfig config = new ConfigLoader(fileSystem, AppData).Load("phone");
        Assert.HasCount(2, config.Sources);
        ProfileStatePaths state = AppData.ForProfile("phone");
        KnownFilesDocument known = new StateFileReader(fileSystem).ReadKnown(state.KnownPath);
        Assert.IsNull(known.LastRunUtc);
        Assert.IsEmpty(known.Files);
        Assert.IsEmpty(new StateFileReader(fileSystem).ReadIgnored(state.IgnoredPath).Files);
    }

    [TestMethod]
    public void Init_WithConfig_AppendsProfileAndCreatesOnlyItsState()
    {
        WriteConfig(ConfigTemplate.Create("phone"));

        int exitCode = new InitCommand(fileSystem, new CapturingOutput()).Execute(AppData, "laptop");

        Assert.AreEqual(ExitCodes.Success, exitCode);
        List<ProfileConfig> profiles = new ConfigLoader(fileSystem, AppData).LoadValidated().Profiles!;
        CollectionAssert.AreEqual(new[] { "phone", "laptop" }, profiles.Select(p => p.Name).ToArray());
        Assert.IsTrue(fileSystem.FileExists(AppData.ForProfile("laptop").KnownPath));
        Assert.IsTrue(fileSystem.FileExists(AppData.ForProfile("laptop").IgnoredPath));
        Assert.IsFalse(fileSystem.FileExists(AppData.ForProfile("phone").KnownPath));
    }

    [TestMethod]
    public void Init_WithExistingProfile_AbortsAndLeavesConfigUnchanged()
    {
        string configContent = WriteConfig(ConfigTemplate.Create("phone"));

        int exitCode = new InitCommand(fileSystem, new CapturingOutput()).Execute(AppData, "PHONE");

        Assert.AreEqual(ExitCodes.Aborted, exitCode);
        Assert.AreEqual(configContent, fileSystem.ReadAllText(AppData.ConfigPath));
        Assert.IsFalse(fileSystem.FileExists(AppData.ForProfile("PHONE").KnownPath));
    }

    [TestMethod]
    public void Init_WithInvalidProfileName_Aborts()
    {
        int exitCode = new InitCommand(fileSystem, new CapturingOutput()).Execute(AppData, "my phone");

        Assert.AreEqual(ExitCodes.Aborted, exitCode);
        Assert.IsFalse(fileSystem.FileExists(AppData.ConfigPath));
    }

    [TestMethod]
    public void Init_WithInvalidConfig_Aborts()
    {
        fileSystem.WriteAllText(AppData.ConfigPath, "my edited config");

        int exitCode = new InitCommand(fileSystem, new CapturingOutput()).Execute(AppData, "phone");

        Assert.AreEqual(ExitCodes.Aborted, exitCode);
        Assert.AreEqual("my edited config", fileSystem.ReadAllText(AppData.ConfigPath));
    }

    private string WriteConfig(AppConfig config)
    {
        string content = JsonSerializer.Serialize(config, JsonDefaults.Options);
        fileSystem.WriteAllText(AppData.ConfigPath, content);
        return content;
    }
}
