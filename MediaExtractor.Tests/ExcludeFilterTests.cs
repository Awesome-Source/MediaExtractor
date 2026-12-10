using MediaExtractor.Scanning;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class ExcludeFilterTests
{
    private readonly ExcludeFilter filter = new(["**/.thumbnails/**", "**/.trashed-*", "**/Thumbs.db"]);

    [TestMethod]
    public void MatchingPaths_AreExcluded()
    {
        Assert.IsTrue(filter.IsExcluded(Path.Combine(".thumbnails", "a.jpg")));
        Assert.IsTrue(filter.IsExcluded(Path.Combine("DCIM", ".thumbnails", "a.jpg")));
        Assert.IsTrue(filter.IsExcluded(Path.Combine("DCIM", ".trashed-1700000000-IMG_1.jpg")));
        Assert.IsTrue(filter.IsExcluded("Thumbs.db"));
        Assert.IsTrue(filter.IsExcluded(Path.Combine("a", "thumbs.db")));
    }

    [TestMethod]
    public void OtherPaths_AreIncluded()
    {
        Assert.IsFalse(filter.IsExcluded(Path.Combine("DCIM", "Camera", "IMG_1.jpg")));
        Assert.IsFalse(filter.IsExcluded(".nomedia"));
    }

    [TestMethod]
    public void EmptyFilter_ExcludesNothing()
    {
        Assert.IsFalse(ExcludeFilter.None.IsExcluded("Thumbs.db"));
    }
}
