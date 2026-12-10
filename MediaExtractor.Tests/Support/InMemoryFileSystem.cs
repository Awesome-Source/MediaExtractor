using System.Text;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Tests.Support;

/// <summary>
/// <see cref="IFileSystem"/> implementation that keeps all files and directories in memory, so
/// tests never touch the disk. Mirrors the behaviour of <see cref="PhysicalFileSystem"/>, including
/// the exception types production code catches. Path roots always exist; paths are compared
/// case-insensitively on Windows. Thread-safe. Test setup and inspection helpers are in
/// InMemoryFileSystem.TestApi.cs.
/// </summary>
internal sealed partial class InMemoryFileSystem : IFileSystem
{
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private readonly Lock syncRoot = new();
    private readonly Dictionary<string, InMemoryFile> files = new(PathComparer);
    private readonly HashSet<string> directories = new(PathComparer);
    private readonly TimeProvider clock;

    /// <param name="clock">Source of the timestamps of new and written files; defaults to the system clock.</param>
    public InMemoryFileSystem(TimeProvider? clock = null)
    {
        this.clock = clock ?? TimeProvider.System;
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public bool FileExists(string path)
    {
        lock (syncRoot)
        {
            return files.ContainsKey(Normalize(path));
        }
    }

    public bool DirectoryExists(string path)
    {
        lock (syncRoot)
        {
            return IsDirectory(Normalize(path));
        }
    }

    public void CreateDirectory(string path)
    {
        lock (syncRoot)
        {
            var missing = new List<string>();
            for (string? current = Normalize(path); current is not null && !IsDirectory(current); current = Path.GetDirectoryName(current))
            {
                if (files.ContainsKey(current))
                {
                    throw new IOException($"Cannot create '{path}' because a file with the name '{current}' already exists.");
                }

                missing.Add(current);
            }

            directories.UnionWith(missing);
        }
    }

    public Stream OpenRead(string path)
    {
        lock (syncRoot)
        {
            return new MemoryStream(GetFile(path).Content, writable: false);
        }
    }

    public Stream CreateNew(string path)
    {
        lock (syncRoot)
        {
            string key = Normalize(path);
            RequireParentDirectory(key, path);
            RequireFree(key, path);
            DateTime now = Now;
            var file = new InMemoryFile([], now, now);
            files.Add(key, file);
            return new InMemoryWriteStream(file, syncRoot, clock);
        }
    }

    public void CopyNoOverwrite(string sourcePath, string destinationPath)
    {
        lock (syncRoot)
        {
            InMemoryFile source = GetFile(sourcePath);
            string key = Normalize(destinationPath);
            RequireParentDirectory(key, destinationPath);
            RequireFree(key, destinationPath);
            files.Add(key, new InMemoryFile(source.Content, Now, source.LastWriteTimeUtc));
        }
    }

    public void Replace(string sourcePath, string destinationPath)
    {
        lock (syncRoot)
        {
            InMemoryFile source = GetFile(sourcePath);
            InMemoryFile destination = GetFile(destinationPath);
            if (ReferenceEquals(source, destination))
            {
                throw new IOException($"The source '{sourcePath}' and destination '{destinationPath}' are the same file.");
            }

            destination.Content = source.Content;
            destination.LastWriteTimeUtc = source.LastWriteTimeUtc;
            files.Remove(Normalize(sourcePath));
        }
    }

    public string ReadAllText(string path)
    {
        using Stream stream = OpenRead(path);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    public IReadOnlyList<FileSystemEntry> EnumerateEntries(string directory)
    {
        lock (syncRoot)
        {
            string key = Normalize(directory);
            if (!IsDirectory(key))
            {
                throw new DirectoryNotFoundException($"Could not find a part of the path '{directory}'.");
            }

            var entries = new List<FileSystemEntry>();
            foreach (string subdirectory in directories.Where(d => IsDirectChild(d, key)))
            {
                entries.Add(new FileSystemEntry(subdirectory, Path.GetFileName(subdirectory), IsDirectory: true, IsLink: false, 0, null, default));
            }

            foreach ((string path, InMemoryFile file) in files.Where(f => IsDirectChild(f.Key, key)))
            {
                entries.Add(new FileSystemEntry(path, Path.GetFileName(path), IsDirectory: false, IsLink: false, file.Content.LongLength, file.CreationTimeUtc, file.LastWriteTimeUtc));
            }

            return entries;
        }
    }

    public void SetCreationTimeUtc(string path, DateTime creationTimeUtc)
    {
        lock (syncRoot)
        {
            GetFile(path).CreationTimeUtc = creationTimeUtc;
        }
    }

    public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc)
    {
        lock (syncRoot)
        {
            GetFile(path).LastWriteTimeUtc = lastWriteTimeUtc;
        }
    }

    /// <summary>
    /// Only fully qualified paths are accepted: a relative or drive-relative path would be resolved
    /// against the physical current directory of the test process.
    /// </summary>
    private static string Normalize(string path)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException($"'{path}' is not a fully qualified path.", nameof(path));
        }

        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static bool IsDirectChild(string path, string directory) =>
        PathComparer.Equals(Path.GetDirectoryName(path), directory);

    /// <summary>Call with the lock held and a normalized path.</summary>
    private bool IsDirectory(string normalizedPath) =>
        directories.Contains(normalizedPath) || PathComparer.Equals(normalizedPath, Path.GetPathRoot(normalizedPath));

    /// <summary>Call with the lock held.</summary>
    private InMemoryFile GetFile(string path)
    {
        string key = Normalize(path);
        if (files.TryGetValue(key, out InMemoryFile? file))
        {
            return file;
        }

        if (IsDirectory(key))
        {
            throw new UnauthorizedAccessException($"Access to the path '{path}' is denied.");
        }

        throw new FileNotFoundException($"Could not find file '{path}'.", path);
    }

    /// <summary>Call with the lock held and a normalized path.</summary>
    private void RequireParentDirectory(string normalizedPath, string path)
    {
        string? parent = Path.GetDirectoryName(normalizedPath);
        if (parent is null || !IsDirectory(parent))
        {
            throw new DirectoryNotFoundException($"Could not find a part of the path '{path}'.");
        }
    }

    /// <summary>Call with the lock held and a normalized path.</summary>
    private void RequireFree(string normalizedPath, string path)
    {
        if (files.ContainsKey(normalizedPath))
        {
            throw new IOException($"The file '{path}' already exists.");
        }

        if (IsDirectory(normalizedPath))
        {
            throw new UnauthorizedAccessException($"Access to the path '{path}' is denied.");
        }
    }
}
