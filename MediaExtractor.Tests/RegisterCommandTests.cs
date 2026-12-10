using MediaExtractor.Commands;
using MediaExtractor.Infrastructure;
using MediaExtractor.State;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class RegisterCommandTests
{
    [TestMethod]
    public void Register_AddsArchiveFiles_KeepsLastRun_AndBacksUp()
    {
        var ws = new TestWorkspace();
        string archive = Path.Combine(ws.Root, "archive");
        ws.CreateFile(archive, Path.Combine("2024", "a.jpg"), "a", TestWorkspace.OldDate);
        ws.CreateFile(archive, Path.Combine("2024", "b.mp4"), "b", TestWorkspace.OldDate);
        ws.CreateFile(archive, "Thumbs.db", "thumbnail cache", TestWorkspace.OldDate);
        string knownBefore = ws.FileSystem.ReadAllText(ws.KnownPath);

        int exitCode = Register(ws, archive);

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        KnownFilesDocument known = ws.ReadKnown();
        Assert.HasCount(2, known.Files);
        Assert.AreEqual<DateTime?>(TestWorkspace.LastRun, known.LastRunUtc);
        Assert.IsTrue(known.Files.All(f => f.FirstSeenUtc == TestWorkspace.Now));
        IReadOnlyList<string> backups = ws.FileSystem.GetFiles(ws.BackupDir, "known_files_*.json");
        Assert.HasCount(1, backups);
        Assert.AreEqual(knownBefore, ws.FileSystem.ReadAllText(backups[0]));
    }

    [TestMethod]
    public void RegisterTwice_DoesNotDuplicateEntries()
    {
        var ws = new TestWorkspace();
        string archive = Path.Combine(ws.Root, "archive");
        ws.CreateFile(archive, "a.jpg", "a", TestWorkspace.OldDate);

        Register(ws, archive);
        Register(ws, archive);

        Assert.HasCount(1, ws.ReadKnown().Files);
        Assert.HasCount(2, ws.FileSystem.GetFiles(ws.BackupDir, "known_files_*.json"));
    }

    [TestMethod]
    public void RegisteredFiles_AreKnownInTheNextRun()
    {
        var ws = new TestWorkspace();
        string archive = Path.Combine(ws.Root, "archive");
        ws.CreateFile(archive, "a.jpg", "a", TestWorkspace.OldDate);
        ws.CreateFile(ws.PhoneSource, "a-on-phone.jpg", "a", TestWorkspace.NewDate);

        Register(ws, archive);
        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
    }

    [TestMethod]
    public void MissingDirectory_Aborts()
    {
        var ws = new TestWorkspace();

        int exitCode = Register(ws, Path.Combine(ws.Root, "does-not-exist"));

        Assert.AreEqual(ExitCodes.Aborted, exitCode);
    }

    private static int Register(TestWorkspace ws, string directory) =>
        new RegisterCommand(ws.FileSystem, ws.Time, ws.Output, ws.Progress)
            .Execute(ws.AppData, TestWorkspace.ProfileName, directory, parallelism: 1, CancellationToken.None);
}
