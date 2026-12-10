using MediaExtractor.Classification;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class FileClassifierTests
{
    private static readonly DateTime Cutoff = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void FileModifiedAfterCutoff_IsNew()
    {
        FileCategory category = FileClassifier.Classify("a", "IMG_1.jpg", Cutoff.AddSeconds(1), new StubLookup(), Cutoff);

        Assert.AreEqual(FileCategory.New, category);
    }

    [TestMethod]
    public void FileModifiedAtCutoff_IsOld()
    {
        FileCategory category = FileClassifier.Classify("a", "IMG_1.jpg", Cutoff, new StubLookup(), Cutoff);

        Assert.AreEqual(FileCategory.Old, category);
    }

    [TestMethod]
    public void FileModifiedBeforeCutoff_IsOld()
    {
        FileCategory category = FileClassifier.Classify("a", "IMG_1.jpg", Cutoff.AddDays(-30), new StubLookup(), Cutoff);

        Assert.AreEqual(FileCategory.Old, category);
    }

    [TestMethod]
    public void WithoutCutoff_EveryUnknownFileIsNew()
    {
        FileCategory category = FileClassifier.Classify("a", "IMG_1.jpg", new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc), new StubLookup(), cutoffUtc: null);

        Assert.AreEqual(FileCategory.New, category);
    }

    [TestMethod]
    public void IgnoredHash_IsIgnored_EvenIfAlsoKnown()
    {
        var lookup = new StubLookup { Ignored = { "a" }, Known = { "a" } };

        FileCategory category = FileClassifier.Classify("a", "IMG_1.jpg", Cutoff.AddDays(1), lookup, Cutoff);

        Assert.AreEqual(FileCategory.Ignored, category);
    }

    [TestMethod]
    public void KnownHash_IsKnown_EvenIfNameIsKnown()
    {
        var lookup = new StubLookup { Known = { "a" }, Names = { "IMG_1.jpg" } };

        FileCategory category = FileClassifier.Classify("a", "IMG_1.jpg", Cutoff.AddDays(1), lookup, Cutoff);

        Assert.AreEqual(FileCategory.Known, category);
    }

    [TestMethod]
    public void UnknownHashWithKnownName_IsChanged_RegardlessOfDate()
    {
        var lookup = new StubLookup { Names = { "IMG_1.jpg" } };

        Assert.AreEqual(FileCategory.Changed, FileClassifier.Classify("b", "img_1.JPG", Cutoff.AddDays(1), lookup, Cutoff));
        Assert.AreEqual(FileCategory.Changed, FileClassifier.Classify("b", "IMG_1.jpg", Cutoff.AddDays(-1), lookup, Cutoff));
    }

    [TestMethod]
    public void MetadataMatchingKnownEntry_IsKnown()
    {
        var lookup = new StubLookup { KnownMetadata = { [Key("IMG_1.jpg")] = "a" } };

        Assert.AreEqual(FileCategory.Known, FileClassifier.ClassifyByMetadata(Key("IMG_1.jpg"), lookup));
    }

    [TestMethod]
    public void MetadataMatchingIgnoredEntry_IsIgnored()
    {
        var lookup = new StubLookup { IgnoredMetadata = { Key("meme.jpg") } };

        Assert.AreEqual(FileCategory.Ignored, FileClassifier.ClassifyByMetadata(Key("meme.jpg"), lookup));
    }

    [TestMethod]
    public void MetadataMatchingKnownEntryWithIgnoredHash_IsIgnored()
    {
        var lookup = new StubLookup { Ignored = { "a" }, KnownMetadata = { [Key("IMG_1.jpg")] = "a" } };

        Assert.AreEqual(FileCategory.Ignored, FileClassifier.ClassifyByMetadata(Key("IMG_1.jpg"), lookup));
    }

    [TestMethod]
    public void MetadataMatch_IgnoresFileNameCase()
    {
        var lookup = new StubLookup { KnownMetadata = { [Key("IMG_1.jpg")] = "a" } };

        Assert.AreEqual(FileCategory.Known, FileClassifier.ClassifyByMetadata(Key("img_1.JPG"), lookup));
    }

    [TestMethod]
    public void MetadataWithoutMatch_NeedsHashing()
    {
        var lookup = new StubLookup { KnownMetadata = { [Key("IMG_1.jpg")] = "a" } };

        Assert.IsNull(FileClassifier.ClassifyByMetadata(Key("IMG_2.jpg"), lookup));
        Assert.IsNull(FileClassifier.ClassifyByMetadata(new FileMetadataKey("IMG_1.jpg", 11, Cutoff), lookup));
        Assert.IsNull(FileClassifier.ClassifyByMetadata(new FileMetadataKey("IMG_1.jpg", 10, Cutoff.AddSeconds(1)), lookup));
    }

    private static FileMetadataKey Key(string fileName) => new(fileName, 10, Cutoff);

    private sealed class StubLookup : IClassificationLookup
    {
        public HashSet<string> Ignored { get; } = [];

        public HashSet<string> Known { get; } = [];

        public HashSet<string> Names { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<FileMetadataKey, string> KnownMetadata { get; } = [];

        public HashSet<FileMetadataKey> IgnoredMetadata { get; } = [];

        public bool IsIgnored(string sha256) => Ignored.Contains(sha256);

        public bool IsKnown(string sha256) => Known.Contains(sha256);

        public bool IsKnownFileName(string fileName) => Names.Contains(fileName);

        public string? FindKnownHash(FileMetadataKey key) => KnownMetadata.GetValueOrDefault(key);

        public bool IsIgnoredByMetadata(FileMetadataKey key) => IgnoredMetadata.Contains(key);
    }
}
