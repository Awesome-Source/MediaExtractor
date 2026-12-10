using System.IO.Enumeration;
using System.Text;

namespace MediaExtractor.Tests.Support;

/// <summary>
/// Setup and inspection helpers of <see cref="InMemoryFileSystem"/> for tests. Unlike the
/// IFileSystem operations these may overwrite and delete files.
/// </summary>
internal sealed partial class InMemoryFileSystem
{
    /// <summary>
    /// Writes a UTF-8 file (without BOM), creating missing parent directories and replacing an
    /// existing file. The last-write time is <paramref name="lastWriteTimeUtc"/> or the current time.
    /// </summary>
    public void WriteAllText(string path, string content, DateTime? lastWriteTimeUtc = null)
    {
        string key = Normalize(path);
        string parent = Path.GetDirectoryName(key) ?? throw new ArgumentException($"'{path}' has no parent directory.", nameof(path));
        lock (syncRoot)
        {
            CreateDirectory(parent);
            RequireNotDirectory(key, path);
            DateTime now = Now;
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            if (files.TryGetValue(key, out InMemoryFile? existing))
            {
                existing.Content = bytes;
                existing.LastWriteTimeUtc = lastWriteTimeUtc ?? now;
            }
            else
            {
                files.Add(key, new InMemoryFile(bytes, now, lastWriteTimeUtc ?? now));
            }
        }
    }

    public byte[] ReadAllBytes(string path)
    {
        lock (syncRoot)
        {
            return [.. GetFile(path).Content];
        }
    }

    public DateTime GetLastWriteTimeUtc(string path)
    {
        lock (syncRoot)
        {
            return GetFile(path).LastWriteTimeUtc;
        }
    }

    public void DeleteFile(string path)
    {
        lock (syncRoot)
        {
            GetFile(path);
            files.Remove(Normalize(path));
        }
    }

    /// <summary>
    /// The files in <paramref name="directory"/> (and its subdirectories if <paramref name="recursive"/>)
    /// whose name matches <paramref name="searchPattern"/> (* and ?), sorted ordinally. Empty if the
    /// directory does not exist.
    /// </summary>
    public IReadOnlyList<string> GetFiles(string directory, string searchPattern = "*", bool recursive = false)
    {
        string root = Normalize(directory);
        lock (syncRoot)
        {
            return files.Keys
                .Where(path => IsBelow(path, root, recursive) && FileSystemName.MatchesSimpleExpression(searchPattern, Path.GetFileName(path)))
                .Order(StringComparer.Ordinal)
                .ToList();
        }
    }

    private static bool IsBelow(string path, string directory, bool recursive)
    {
        for (string? parent = Path.GetDirectoryName(path); parent is not null; parent = Path.GetDirectoryName(parent))
        {
            if (PathComparer.Equals(parent, directory))
            {
                return true;
            }

            if (!recursive)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Call with the lock held and a normalized path.</summary>
    private void RequireNotDirectory(string normalizedPath, string path)
    {
        if (IsDirectory(normalizedPath))
        {
            throw new UnauthorizedAccessException($"Access to the path '{path}' is denied.");
        }
    }
}
