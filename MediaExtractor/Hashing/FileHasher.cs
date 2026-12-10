using MediaExtractor.Infrastructure;

namespace MediaExtractor.Hashing;

/// <summary>Computes the SHA-256 of a file, opened read-only with FileShare.Read.</summary>
public sealed class FileHasher(IFileSystem fileSystem)
{
    public string ComputeSha256(string path)
    {
        using Stream stream = fileSystem.OpenRead(path);
        return Sha256Stream.Compute(stream);
    }
}
