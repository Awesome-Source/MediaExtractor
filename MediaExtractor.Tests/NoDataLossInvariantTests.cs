using System.Security.Cryptography;
using MediaExtractor.State;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

/// <summary>
/// The core safety guarantee: a run never deletes, renames or changes any file in the source,
/// ignore or target directories. Every file that existed before a run must still exist afterwards
/// with the same size, last-write time and content.
/// </summary>
[TestClass]
public sealed class NoDataLossInvariantTests
{
    [TestMethod]
    public void Runs_NeverDeleteRenameOrChangeExistingFiles()
    {
        var ws = new TestWorkspace();
        ws.WriteKnown(new KnownFilesDocument { LastRunUtc = TestWorkspace.LastRun, Files = [TestWorkspace.KnownEntry("known", "IMG_1.jpg")] });
        ws.WriteIgnored(new IgnoredFilesDocument { Files = [TestWorkspace.IgnoredEntry("ignored", "meme.jpg")] });

        // Sources: new, old, changed, known, ignored, duplicate and excluded files.
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "new.jpg"), "new", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "old.jpg"), "old", TestWorkspace.OldDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "IMG_1.jpg"), "edited", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "known.jpg"), "known", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", "meme.jpg"), "ignored", TestWorkspace.NewDate);
        ws.CreateFile(ws.PhoneSource, Path.Combine("DCIM", ".thumbnails", "t.jpg"), "thumb", TestWorkspace.NewDate);
        ws.CreateFile(ws.PcSource, "duplicate.jpg", "new", TestWorkspace.NewDate);
        ws.CreateFile(ws.PcSource, "collides.jpg", "pc file", TestWorkspace.NewDate);

        // Ignore directory and pre-existing target files (one collision, one already present).
        ws.CreateFile(ws.IgnoreDir, "sticker.webp", "sticker", TestWorkspace.OldDate);
        ws.CreateFile(ws.AddedNew, Path.Combine("pc", "collides.jpg"), "different content", TestWorkspace.OldDate);
        ws.CreateFile(ws.AddedOld, Path.Combine("phone", "DCIM", "old.jpg"), "old", TestWorkspace.OldDate);

        Dictionary<string, string> beforeFirstRun = Snapshot(ws);
        ws.Run();
        Dictionary<string, string> afterFirstRun = Snapshot(ws);
        AssertNothingLost(beforeFirstRun, afterFirstRun);

        // Second run, with a new file that collides with a file copied by the first run.
        ws.Time.UtcNow = ws.Time.UtcNow.AddHours(1);
        ws.CreateFile(ws.PcSource, Path.Combine("sub", "new.jpg"), "second run", TestWorkspace.Now.AddMinutes(30));
        ws.CreateFile(ws.AddedNew, Path.Combine("pc", "sub", "new.jpg"), "unrelated", TestWorkspace.OldDate);
        Dictionary<string, string> beforeSecondRun = Snapshot(ws);
        ws.Run();
        AssertNothingLost(beforeSecondRun, Snapshot(ws));
    }

    private static void AssertNothingLost(Dictionary<string, string> before, Dictionary<string, string> after)
    {
        foreach ((string path, string fingerprint) in before)
        {
            Assert.IsTrue(after.TryGetValue(path, out string? current), $"File disappeared: {path}");
            Assert.AreEqual(fingerprint, current, $"File changed: {path}");
        }
    }

    /// <summary>Path → size | last-write ticks | SHA-256 of every file in the source, ignore and target directories.</summary>
    private static Dictionary<string, string> Snapshot(TestWorkspace ws) =>
        new[] { ws.PhoneSource, ws.PcSource, ws.IgnoreDir, ws.AddedNew, ws.AddedOld, ws.Changed }
            .SelectMany(ws.FilesIn)
            .ToDictionary(path => path, path => Fingerprint(ws.FileSystem, path));

    private static string Fingerprint(InMemoryFileSystem fileSystem, string path)
    {
        byte[] content = fileSystem.ReadAllBytes(path);
        string sha256 = Convert.ToHexStringLower(SHA256.HashData(content));
        return $"{content.Length}|{fileSystem.GetLastWriteTimeUtc(path).Ticks}|{sha256}";
    }
}
