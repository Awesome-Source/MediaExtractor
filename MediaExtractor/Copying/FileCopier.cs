using MediaExtractor.Hashing;
using MediaExtractor.Infrastructure;
using MediaExtractor.Scanning;

namespace MediaExtractor.Copying;

/// <summary>
/// Copies one file into a new target file (FileMode.CreateNew), carries over the file dates
/// and verifies the copy by hashing the target. Never deletes anything: a failed copy keeps
/// whatever was written.
/// </summary>
public sealed class FileCopier(IFileSystem fileSystem, FileHasher hasher)
{
    /// <summary>Returns null on success, otherwise the reason for the failure.</summary>
    public string? CopyVerified(ScannedFile source, string expectedSha256, string targetPath)
    {
        string directory = Path.GetDirectoryName(targetPath) ?? throw new IOException($"Invalid target path '{targetPath}'.");
        fileSystem.CreateDirectory(directory);

        string copiedSha256;
        using (Stream input = fileSystem.OpenRead(source.FullPath))
        using (Stream output = fileSystem.CreateNew(targetPath))
        {
            copiedSha256 = Sha256Stream.Compute(input, copyTo: output);
        }

        ApplyTimestamps(source, targetPath);

        if (!string.Equals(copiedSha256, expectedSha256, StringComparison.Ordinal))
        {
            return $"the source changed after it was hashed (expected {expectedSha256}, copied {copiedSha256}); the target file was kept";
        }

        string targetSha256 = hasher.ComputeSha256(targetPath);
        if (!string.Equals(targetSha256, expectedSha256, StringComparison.Ordinal))
        {
            return $"verification failed: target hash {targetSha256} differs from source hash {expectedSha256}; the target file was kept";
        }

        return null;
    }

    private void ApplyTimestamps(ScannedFile source, string targetPath)
    {
        // Creation time first: where the file system has no creation time (e.g. Linux),
        // setting it changes the last-write time instead, which is then corrected below.
        if (source.CreatedUtc is DateTime createdUtc)
        {
            try
            {
                fileSystem.SetCreationTimeUtc(targetPath, createdUtc);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException or ArgumentOutOfRangeException)
            {
                // Creation time is informational only; ignore where unsupported.
            }
        }

        fileSystem.SetLastWriteTimeUtc(targetPath, source.ModifiedUtc);
    }
}
