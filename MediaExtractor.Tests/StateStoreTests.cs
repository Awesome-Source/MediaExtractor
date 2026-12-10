using MediaExtractor.Infrastructure;
using MediaExtractor.State;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class StateStoreTests
{
    private static readonly string StateDirectory = TestPaths.Combine("state");

    private readonly InMemoryFileSystem fileSystem = new();

    public StateStoreTests() => fileSystem.CreateDirectory(StateDirectory);

    [TestMethod]
    public void WriteThenRead_RoundTripsSortedEntries_AndLeavesNoTempFile()
    {
        string path = Path.Combine(StateDirectory, StateFiles.KnownFileName);
        fileSystem.WriteAllText(path, "{}");
        KnownFileEntry later = TestWorkspace.KnownEntry("later", "b.jpg");
        later.FirstSeenUtc = TestWorkspace.Now;
        KnownFileEntry earlier = TestWorkspace.KnownEntry("earlier", "a.jpg");
        var document = new KnownFilesDocument { LastRunUtc = TestWorkspace.LastRun, Files = [later, earlier] };

        new StateFileWriter(fileSystem).WriteKnown(path, document);
        KnownFilesDocument read = new StateFileReader(fileSystem).ReadKnown(path);

        Assert.AreEqual<DateTime?>(TestWorkspace.LastRun, read.LastRunUtc);
        Assert.HasCount(2, read.Files);
        Assert.AreEqual("a.jpg", read.Files[0].FileName);
        Assert.AreEqual("b.jpg", read.Files[1].FileName);
        Assert.IsEmpty(fileSystem.GetFiles(StateDirectory, "*.tmp"));
    }

    [TestMethod]
    public void Timestamps_AreWrittenAsUtcIso8601()
    {
        string path = Path.Combine(StateDirectory, StateFiles.KnownFileName);
        fileSystem.WriteAllText(path, "{}");
        var document = new KnownFilesDocument { LastRunUtc = new DateTime(2026, 11, 28, 18, 4, 11, DateTimeKind.Utc) };

        new StateFileWriter(fileSystem).WriteKnown(path, document);
        string json = fileSystem.ReadAllText(path);

        Assert.IsTrue(json.Contains("\"last_run_utc\": \"2026-11-28T18:04:11Z\"", StringComparison.Ordinal), json);
    }

    [TestMethod]
    public void NullLastRun_IsWrittenAsNull()
    {
        string path = Path.Combine(StateDirectory, StateFiles.KnownFileName);
        fileSystem.WriteAllText(path, "{}");

        new StateFileWriter(fileSystem).WriteKnown(path, new KnownFilesDocument());
        KnownFilesDocument read = new StateFileReader(fileSystem).ReadKnown(path);

        Assert.IsNull(read.LastRunUtc);
        Assert.IsTrue(fileSystem.ReadAllText(path).Contains("\"last_run_utc\": null", StringComparison.Ordinal));
    }

    [TestMethod]
    public void InvalidJson_ReportsFileAndLine()
    {
        string path = Path.Combine(StateDirectory, StateFiles.KnownFileName);
        fileSystem.WriteAllText(path, "{\n  \"schema_version\": 1,\n  \"files\": [ oops ]\n}");

        FatalException ex = Assert.ThrowsExactly<FatalException>(() => new StateFileReader(fileSystem).ReadKnown(path));

        Assert.IsTrue(ex.Message.Contains(StateFiles.KnownFileName, StringComparison.Ordinal), ex.Message);
        Assert.IsTrue(ex.Message.Contains("line 3", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void MissingFile_Throws()
    {

        FatalException ex = Assert.ThrowsExactly<FatalException>(
            () => new StateFileReader(fileSystem).ReadIgnored(Path.Combine(StateDirectory, StateFiles.IgnoredFileName)));

        Assert.IsTrue(ex.Message.Contains("not found", StringComparison.Ordinal), ex.Message);
    }

    [TestMethod]
    public void InvalidHash_Throws()
    {
        string path = Path.Combine(StateDirectory, StateFiles.IgnoredFileName);
        fileSystem.WriteAllText(path, "{ \"schema_version\": 1, \"files\": [ { \"sha256\": \"xyz\", \"file_name\": \"a.jpg\" } ] }");

        Assert.ThrowsExactly<FatalException>(() => new StateFileReader(fileSystem).ReadIgnored(path));
    }

    [TestMethod]
    public void Backup_WithSameTimestamp_AppendsSuffix_AndNeverOverwrites()
    {
        string path = Path.Combine(StateDirectory, StateFiles.KnownFileName);
        string backupDirectory = Path.Combine(StateDirectory, "backup");
        var backup = new StateBackup(fileSystem);

        fileSystem.WriteAllText(path, "first");
        string first = backup.Create(path, backupDirectory, "2026_12_04__12_00_00");
        fileSystem.WriteAllText(path, "second");
        string second = backup.Create(path, backupDirectory, "2026_12_04__12_00_00");

        Assert.AreEqual(Path.Combine(backupDirectory, "known_files_2026_12_04__12_00_00.json"), first);
        Assert.AreEqual(Path.Combine(backupDirectory, "known_files_2026_12_04__12_00_00_2.json"), second);
        Assert.AreEqual("first", fileSystem.ReadAllText(first));
        Assert.AreEqual("second", fileSystem.ReadAllText(second));
    }

    [TestMethod]
    public void HashInBothFiles_IsReportedAndTreatedAsIgnored()
    {
        var known = new KnownFilesDocument { Files = [TestWorkspace.KnownEntry("x", "a.jpg")] };
        var ignored = new IgnoredFilesDocument { Files = [TestWorkspace.IgnoredEntry("x", "a.jpg")] };

        var index = new FileStateIndex(known, ignored);

        Assert.HasCount(1, index.ConflictingHashes);
        Assert.IsTrue(index.IsIgnored(TestWorkspace.Sha256("x")));
    }
}
