using MediaExtractor.Copying;
using MediaExtractor.Hashing;
using MediaExtractor.Tests.Support;

namespace MediaExtractor.Tests;

[TestClass]
public sealed class TargetPathResolverTests
{
    private static readonly string TargetDirectory = TestPaths.Combine("target");

    private readonly InMemoryFileSystem fileSystem = new();
    private readonly TargetPathResolver resolver;

    public TargetPathResolverTests()
    {
        fileSystem.CreateDirectory(TargetDirectory);
        resolver = new TargetPathResolver(fileSystem, new FileHasher(fileSystem));
    }

    [TestMethod]
    public void FreePath_IsUsed()
    {
        string planned = Path.Combine(TargetDirectory, "a.jpg");

        TargetResolution resolution = resolver.Resolve(planned, TestWorkspace.Sha256("mine"));

        Assert.AreEqual(planned, resolution.TargetPath);
        Assert.IsFalse(resolution.AlreadyPresent);
    }

    [TestMethod]
    public void TakenByOtherContent_UsesFirstFreeSuffix()
    {
        string planned = Path.Combine(TargetDirectory, "a.jpg");
        fileSystem.WriteAllText(planned, "other");
        fileSystem.WriteAllText(Path.Combine(TargetDirectory, "a_1.jpg"), "another");

        TargetResolution resolution = resolver.Resolve(planned, TestWorkspace.Sha256("mine"));

        Assert.AreEqual(Path.Combine(TargetDirectory, "a_2.jpg"), resolution.TargetPath);
        Assert.IsFalse(resolution.AlreadyPresent);
    }

    [TestMethod]
    public void SameContent_IsAlreadyPresent()
    {
        string planned = Path.Combine(TargetDirectory, "a.jpg");
        fileSystem.WriteAllText(planned, "other");
        fileSystem.WriteAllText(Path.Combine(TargetDirectory, "a_1.jpg"), "mine");

        TargetResolution resolution = resolver.Resolve(planned, TestWorkspace.Sha256("mine"));

        Assert.AreEqual(Path.Combine(TargetDirectory, "a_1.jpg"), resolution.TargetPath);
        Assert.IsTrue(resolution.AlreadyPresent);
    }

    [TestMethod]
    public void NameWithoutBaseName_GetsSuffixAtTheEnd()
    {
        string planned = Path.Combine(TargetDirectory, ".nomedia");
        fileSystem.WriteAllText(planned, "other");

        TargetResolution resolution = resolver.Resolve(planned, TestWorkspace.Sha256("mine"));

        Assert.AreEqual(Path.Combine(TargetDirectory, ".nomedia_1"), resolution.TargetPath);
    }
}
