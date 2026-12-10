using System.Security;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Scanning;

/// <summary>
/// Recursively enumerates a directory tree in a deterministic order. Symbolic links and
/// junctions to directories are not followed; directories that cannot be listed are
/// recorded and skipped. Stops early (with a partial result) when cancellation is requested.
/// </summary>
public sealed class FileScanner(IFileSystem fileSystem)
{
    public ScanResult Scan(string sourceName, string rootPath, ExcludeFilter filter, CancellationToken cancellationToken)
    {
        var result = new ScanResult();

        // Relative paths are built from entry names, so this works for device paths (mtp://) too.
        var pending = new Stack<(string FullPath, string RelativePath)>();
        pending.Push((rootPath, string.Empty));

        while (pending.Count > 0 && !cancellationToken.IsCancellationRequested)
        {
            (string directory, string relativeDirectory) = pending.Pop();
            IReadOnlyList<FileSystemEntry> entries;
            try
            {
                entries = fileSystem.EnumerateEntries(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                result.InaccessiblePaths.Add(new PathIssue(directory, ex.Message));
                continue;
            }

            var subdirectories = new List<(string FullPath, string RelativePath)>();
            foreach (FileSystemEntry entry in entries.OrderBy(e => e.Name, StringComparer.Ordinal))
            {
                string relativePath = Path.Combine(relativeDirectory, entry.Name);
                if (entry.IsDirectory)
                {
                    if (entry.IsLink)
                    {
                        result.SkippedLinks.Add(entry.FullPath);
                    }
                    else
                    {
                        subdirectories.Add((entry.FullPath, relativePath));
                    }

                    continue;
                }

                if (filter.IsExcluded(relativePath))
                {
                    result.ExcludedCount++;
                    continue;
                }

                result.Files.Add(new ScannedFile(
                    sourceName,
                    rootPath,
                    entry.FullPath,
                    relativePath,
                    entry.Length,
                    entry.CreationTimeUtc,
                    entry.LastWriteTimeUtc));
            }

            // Push in reverse so that subdirectories are visited in name order.
            for (int i = subdirectories.Count - 1; i >= 0; i--)
            {
                pending.Push(subdirectories[i]);
            }
        }

        return result;
    }
}
