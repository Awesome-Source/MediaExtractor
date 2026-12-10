using System.Text.Json;
using MediaExtractor.Configuration;
using MediaExtractor.Infrastructure;
using MediaExtractor.State;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class RunCommandTests
{
    [TestMethod]
    public void NewAndOldFiles_AreSplitByCutoff()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "new.jpg"), "new", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "old.jpg"), "old", TestWorkspace.OldDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.IsTrue(ws.FileSystem.FileExists(Path.Combine(ws.AddedNew, "phone", "DCIM", "new.jpg")));
        Assert.IsTrue(ws.FileSystem.FileExists(Path.Combine(ws.AddedOld, "phone", "DCIM", "old.jpg")));
        Assert.HasCount(1, ws.FilesIn(ws.AddedNew));
        Assert.HasCount(1, ws.FilesIn(ws.AddedOld));
        Assert.IsEmpty(ws.FilesIn(ws.Changed));
    }

    [TestMethod]
    public void WithoutLastRun_EveryUnknownFileIsNew()
    {
        var ws = new TestWorkspace();
        ws.WriteKnown(new KnownFilesDocument { LastRunUtc = null });
        ws.CreateFile(ws.PhoneSource, "ancient.jpg", "ancient", new DateTime(2005, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.IsTrue(ws.FileSystem.FileExists(Path.Combine(ws.AddedNew, "phone", "ancient.jpg")));
        Assert.IsEmpty(ws.FilesIn(ws.AddedOld));
    }

    [TestMethod]
    public void CopiedFiles_AreRegistered_AndLastRunIsTheStartTime()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);
        ws.CreateFile(ws.PcSource, "b.pdf", "b", TestWorkspace.OldDate);

        ws.Run();

        KnownFilesDocument known = ws.ReadKnown();
        Assert.AreEqual<DateTime?>(TestWorkspace.Now, known.LastRunUtc);
        Assert.HasCount(2, known.Files);
        Assert.IsTrue(known.Files.Any(f => f.Sha256 == TestWorkspace.Sha256("a") && f.FileName == "a.jpg" && f.Extension == ".jpg"));
        Assert.IsTrue(known.Files.Any(f => f.Sha256 == TestWorkspace.Sha256("b") && f.ModifiedUtc == TestWorkspace.OldDate));
    }

    [TestMethod]
    public void CopiedFiles_KeepTheirLastWriteTime()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);

        ws.Run();

        Assert.AreEqual(TestWorkspace.NewDate, ws.FileSystem.GetLastWriteTimeUtc(Path.Combine(ws.AddedNew, "phone", "a.jpg")));
    }

    [TestMethod]
    public void IgnoredAndKnownFiles_AreSkipped()
    {
        var ws = new TestWorkspace();
        ws.WriteKnown(new KnownFilesDocument { LastRunUtc = TestWorkspace.LastRun, Files = [TestWorkspace.KnownEntry("known", "archived.jpg")] });
        ws.WriteIgnored(new IgnoredFilesDocument { Files = [TestWorkspace.IgnoredEntry("ignored", "meme.jpg")] });
        ws.CreateFile(ws.PhoneSource, "copy-of-known.jpg", "known", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, "copy-of-ignored.jpg", "ignored", TestWorkspace.NewDate);
        ws.CreateFile(ws.IgnoreDir, "sticker.webp", "sticker", TestWorkspace.OldDate);
        ws.CreateFile(ws.PcSource, "sticker-copy.webp", "sticker", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine(".thumbnails", "thumb.jpg"), "thumbnail", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
        Assert.IsEmpty(ws.FilesIn(ws.AddedOld));
        Assert.IsEmpty(ws.FilesIn(ws.Changed));

        IgnoredFilesDocument ignored = ws.ReadIgnored();
        Assert.HasCount(2, ignored.Files);
        IgnoredFileEntry sticker = ignored.Files.Single(f => f.Sha256 == TestWorkspace.Sha256("sticker"));
        Assert.AreEqual(TestWorkspace.Now, sticker.AddedUtc);

        JsonElement counts = ws.ReadSingleReport().GetProperty("counts");
        Assert.AreEqual(1, counts.GetProperty("known_files").GetInt32());
        Assert.AreEqual(2, counts.GetProperty("ignored_files").GetInt32());
        Assert.AreEqual(1, counts.GetProperty("newly_ignored").GetInt32());
    }

    [TestMethod]
    public void KnownNameWithUnknownContent_GoesToChanged()
    {
        var ws = new TestWorkspace();
        ws.WriteKnown(new KnownFilesDocument { LastRunUtc = TestWorkspace.LastRun, Files = [TestWorkspace.KnownEntry("version 1", "IMG_1.jpg")] });
        // A different last-write time than the known entry, so the file is hashed (no metadata match).
        ws.CreateFile(ws.PhoneSource, Path.Combine("Camera", "img_1.JPG"), "version 2", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        string target = Path.Combine(ws.Changed, "phone", "Camera", "img_1.JPG");
        Assert.IsTrue(ws.FileSystem.FileExists(target));
        Assert.AreEqual("version 2", ws.FileSystem.ReadAllText(target));
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
        Assert.IsEmpty(ws.FilesIn(ws.AddedOld));
        Assert.AreEqual(1, ws.ReadSingleReport().GetProperty("changed_files").GetArrayLength());
    }

    [TestMethod]
    public void FilesMatchingStateByNameSizeAndDate_AreSkippedWithoutHashing()
    {
        var ws = new TestWorkspace();
        ws.WriteKnown(new KnownFilesDocument { LastRunUtc = TestWorkspace.LastRun, Files = [TestWorkspace.KnownEntry("version 1", "IMG_1.jpg")] });
        ws.WriteIgnored(new IgnoredFilesDocument { Files = [TestWorkspace.IgnoredEntry("ignored", "meme.jpg")] });

        // Same name, size and last-write time as the state entries: treated as known / ignored
        // even though the content differs, because matched files are not hashed.
        ws.CreateFile(ws.PhoneSource, Path.Combine("Camera", "img_1.JPG"), "version 2", TestWorkspace.OldDate);
        ws.CreateFile(ws.PhoneSource, "meme.jpg", "IGNORED", TestWorkspace.OldDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
        Assert.IsEmpty(ws.FilesIn(ws.AddedOld));
        Assert.IsEmpty(ws.FilesIn(ws.Changed));

        JsonElement counts = ws.ReadSingleReport().GetProperty("counts");
        Assert.AreEqual(1, counts.GetProperty("known_files").GetInt32());
        Assert.AreEqual(1, counts.GetProperty("ignored_files").GetInt32());
        Assert.AreEqual(2, counts.GetProperty("matched_by_metadata").GetInt32());
    }

    [TestMethod]
    public void DuplicateContentWithinRun_IsCopiedOnce()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.PhoneSource, "a.jpg", "same", TestWorkspace.NewDate);
        ws.CreateFile(ws.PcSource, "b.jpg", "same", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        IReadOnlyList<string> copied = ws.FilesIn(ws.AddedNew);
        Assert.HasCount(1, copied);
        Assert.AreEqual(Path.Combine(ws.AddedNew, "phone", "a.jpg"), copied[0]);

        JsonElement report = ws.ReadSingleReport();
        Assert.AreEqual(1, report.GetProperty("counts").GetProperty("duplicates_within_run").GetInt32());
        Assert.AreEqual(
            Path.Combine(ws.PcSource, "b.jpg"),
            report.GetProperty("duplicates_within_run")[0].GetProperty("source_path").GetString());
    }

    [TestMethod]
    public void NameCollision_UsesSuffix_IsReported_AndKeepsExistingFile()
    {
        var ws = new TestWorkspace();
        string existing = ws.CreateFile(ws.AddedNew, Path.Combine("phone", "a.jpg"), "someone else's file", TestWorkspace.OldDate);
        ws.CreateFile(ws.PhoneSource, "a.jpg", "mine", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.CompletedWithWarnings, exitCode);
        Assert.AreEqual("someone else's file", ws.FileSystem.ReadAllText(existing));
        Assert.AreEqual("mine", ws.FileSystem.ReadAllText(Path.Combine(ws.AddedNew, "phone", "a_1.jpg")));
        Assert.AreEqual(1, ws.ReadSingleReport().GetProperty("name_collisions").GetArrayLength());
    }

    [TestMethod]
    public void SameContentAlreadyInTarget_IsAlreadyPresent()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.AddedNew, Path.Combine("phone", "a.jpg"), "mine", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, "a.jpg", "mine", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.HasCount(1, ws.FilesIn(ws.AddedNew));
        Assert.AreEqual(1, ws.ReadSingleReport().GetProperty("counts").GetProperty("already_present").GetInt32());
        Assert.HasCount(1, ws.ReadKnown().Files);
    }

    [TestMethod]
    public void MissingSourceDirectory_RunContinuesWithOtherSources()
    {
        var ws = new TestWorkspace();
        ws.Profile.SourceDirectories!.Add(new SourceDirectoryConfig { Name = "sdcard", Path = Path.Combine(ws.Root, "sources", "missing") });
        ws.SaveConfig();
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.CompletedWithWarnings, exitCode);
        Assert.IsTrue(ws.FileSystem.FileExists(Path.Combine(ws.AddedNew, "phone", "a.jpg")));
        Assert.IsTrue(ws.Output.Text.Contains("sdcard", StringComparison.Ordinal));
        Assert.AreEqual(1, ws.ReadSingleReport().GetProperty("missing_sources").GetArrayLength());
    }

    [TestMethod]
    public void MissingStateFile_AbortsWithoutCopying()
    {
        var ws = new TestWorkspace();
        ws.FileSystem.DeleteFile(ws.IgnoredPath);
        string knownBefore = ws.FileSystem.ReadAllText(ws.KnownPath);
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Aborted, exitCode);
        Assert.IsTrue(ws.Output.Text.Contains(StateFiles.IgnoredFileName, StringComparison.Ordinal), ws.Output.Text);
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
        Assert.AreEqual(knownBefore, ws.FileSystem.ReadAllText(ws.KnownPath));
    }

    [TestMethod]
    public void Backup_IsWrittenBeforeStateFilesChange()
    {
        var ws = new TestWorkspace();
        string knownBefore = ws.FileSystem.ReadAllText(ws.KnownPath);
        string ignoredBefore = ws.FileSystem.ReadAllText(ws.IgnoredPath);
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);

        ws.Run();

        IReadOnlyList<string> knownBackups = ws.FileSystem.GetFiles(ws.BackupDir, "known_files_*.json");
        IReadOnlyList<string> ignoredBackups = ws.FileSystem.GetFiles(ws.BackupDir, "ignored_files_*.json");
        Assert.HasCount(1, knownBackups);
        Assert.HasCount(1, ignoredBackups);
        Assert.AreEqual(Path.Combine(ws.BackupDir, "known_files_2026_12_04__12_00_00.json"), knownBackups[0]);
        Assert.AreEqual(knownBefore, ws.FileSystem.ReadAllText(knownBackups[0]));
        Assert.AreEqual(ignoredBefore, ws.FileSystem.ReadAllText(ignoredBackups[0]));
        Assert.AreNotEqual(knownBefore, ws.FileSystem.ReadAllText(ws.KnownPath));
    }

    [TestMethod]
    public void FailedBackup_AbortsWithoutChangingState()
    {
        var ws = new TestWorkspace();
        ws.FileSystem.WriteAllText(ws.BackupDir, "a file where the backup directory should be");
        string knownBefore = ws.FileSystem.ReadAllText(ws.KnownPath);
        string ignoredBefore = ws.FileSystem.ReadAllText(ws.IgnoredPath);
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);

        int exitCode = ws.Run();

        Assert.AreEqual(ExitCodes.Aborted, exitCode);
        Assert.AreEqual(knownBefore, ws.FileSystem.ReadAllText(ws.KnownPath));
        Assert.AreEqual(ignoredBefore, ws.FileSystem.ReadAllText(ws.IgnoredPath));
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
    }

    [TestMethod]
    public void DryRun_CopiesNothing_AndKeepsStateFiles()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, "b.jpg", "b", TestWorkspace.OldDate);
        ws.CreateFile(ws.IgnoreDir, "c.jpg", "c", TestWorkspace.OldDate);
        string knownBefore = Convert.ToHexString(ws.FileSystem.ReadAllBytes(ws.KnownPath));
        string ignoredBefore = Convert.ToHexString(ws.FileSystem.ReadAllBytes(ws.IgnoredPath));
        DateTime knownWriteTime = ws.FileSystem.GetLastWriteTimeUtc(ws.KnownPath);
        DateTime ignoredWriteTime = ws.FileSystem.GetLastWriteTimeUtc(ws.IgnoredPath);

        int exitCode = ws.Run(dryRun: true);

        Assert.AreEqual(ExitCodes.Success, exitCode, ws.Output.Text);
        Assert.IsEmpty(ws.FilesIn(ws.AddedNew));
        Assert.IsEmpty(ws.FilesIn(ws.AddedOld));
        Assert.IsEmpty(ws.FilesIn(ws.Changed));
        Assert.AreEqual(knownBefore, Convert.ToHexString(ws.FileSystem.ReadAllBytes(ws.KnownPath)));
        Assert.AreEqual(ignoredBefore, Convert.ToHexString(ws.FileSystem.ReadAllBytes(ws.IgnoredPath)));
        Assert.AreEqual(knownWriteTime, ws.FileSystem.GetLastWriteTimeUtc(ws.KnownPath));
        Assert.AreEqual(ignoredWriteTime, ws.FileSystem.GetLastWriteTimeUtc(ws.IgnoredPath));
        Assert.HasCount(1, ws.FileSystem.GetFiles(ws.BackupDir, "known_files_*.json"));

        JsonElement added = ws.ReadSingleReport().GetProperty("targets")[0];
        Assert.AreEqual("added_new", added.GetProperty("target").GetString());
        Assert.AreEqual(1, added.GetProperty("file_count").GetInt32());
    }

    [TestMethod]
    public void InterruptedRun_KeepsLastRun_AndRegistersOnlyCopiedFiles()
    {
        var ws = new TestWorkspace();
        ws.CreateFile(ws.PhoneSource, "a.jpg", "a", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, "b.jpg", "b", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, "c.jpg", "c", TestWorkspace.NewDate);
        using var cancellation = new CancellationTokenSource();
        ws.Progress.CancelAfterFirstCopy = cancellation;

        int exitCode = ws.Run(cancellationToken: cancellation.Token);

        Assert.AreEqual(ExitCodes.CompletedWithWarnings, exitCode);
        Assert.HasCount(1, ws.FilesIn(ws.AddedNew));
        KnownFilesDocument known = ws.ReadKnown();
        Assert.AreEqual<DateTime?>(TestWorkspace.LastRun, known.LastRunUtc);
        Assert.HasCount(1, known.Files);
        Assert.AreEqual(Path.Combine(ws.AddedNew, "phone", "a.jpg"), ws.FilesIn(ws.AddedNew)[0]);

        JsonElement report = ws.ReadSingleReport();
        Assert.IsTrue(report.GetProperty("interrupted").GetBoolean());
        Assert.AreEqual(2, report.GetProperty("counts").GetProperty("not_copied_due_to_interruption").GetInt32());
    }
}
