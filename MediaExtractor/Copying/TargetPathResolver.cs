using MediaExtractor.Hashing;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Copying;

/// <summary>
/// Finds the target path for a file: the planned path if it is free; otherwise name_1.ext,
/// name_2.ext, … (first free name). If one of the checked names already holds the same
/// content, that file is reported as already present.
/// </summary>
public sealed class TargetPathResolver(IFileSystem fileSystem, FileHasher hasher)
{
    public TargetResolution Resolve(string plannedPath, string sha256)
    {
        string directory = Path.GetDirectoryName(plannedPath) ?? string.Empty;
        string fileName = Path.GetFileName(plannedPath);
        string extension = Path.GetExtension(fileName);
        string baseName = fileName[..^extension.Length];
        if (baseName.Length == 0)
        {
            // Names like ".nomedia": append the counter to the whole name.
            baseName = fileName;
            extension = string.Empty;
        }

        for (int counter = 0; ; counter++)
        {
            string candidate = counter == 0 ? plannedPath : Path.Combine(directory, $"{baseName}_{counter}{extension}");
            if (fileSystem.DirectoryExists(candidate))
            {
                continue;
            }

            if (!fileSystem.FileExists(candidate))
            {
                return new TargetResolution(candidate, AlreadyPresent: false);
            }

            if (string.Equals(hasher.ComputeSha256(candidate), sha256, StringComparison.Ordinal))
            {
                return new TargetResolution(candidate, AlreadyPresent: true);
            }
        }
    }
}
