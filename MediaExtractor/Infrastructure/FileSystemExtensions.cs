using System.Text;

namespace MediaExtractor.Infrastructure;

/// <summary>Convenience operations built on top of <see cref="IFileSystem"/>.</summary>
public static class FileSystemExtensions
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Writes a new UTF-8 text file. Fails if the file already exists.</summary>
    public static void WriteNewTextFile(this IFileSystem fileSystem, string path, string content, bool flushToDisk = false)
    {
        using Stream stream = fileSystem.CreateNew(path);
        using var writer = new StreamWriter(stream, Utf8WithoutBom);
        writer.Write(content);
        writer.Flush();
        if (flushToDisk && stream is FileStream fileStream)
        {
            fileStream.Flush(flushToDisk: true);
        }
    }
}
