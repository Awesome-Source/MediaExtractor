namespace MediaExtractor.Infrastructure;

/// <summary>
/// Replaces a file's content safely: the content is written to a new temp file in the same
/// directory and then swapped in with File.Replace, so a crash never leaves a half-written file.
/// Used only for the program's own files (state files and config.json).
/// </summary>
public sealed class AtomicFileWriter(IFileSystem fileSystem)
{
    public void Write(string path, string content)
    {
        string fullPath = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(fullPath) ?? throw new IOException($"'{path}' has no parent directory.");
        string tempPath = UniqueFileName.FindFree(fileSystem, directory, Path.GetFileName(fullPath), ".tmp");
        fileSystem.WriteNewTextFile(tempPath, content + Environment.NewLine, flushToDisk: true);
        fileSystem.Replace(tempPath, fullPath);
    }
}
