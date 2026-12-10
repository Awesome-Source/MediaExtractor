namespace MediaExtractor.Tests.Support;

/// <summary>The content and timestamps of one file in an <see cref="InMemoryFileSystem"/>.</summary>
internal sealed class InMemoryFile(byte[] content, DateTime creationTimeUtc, DateTime lastWriteTimeUtc)
{
    public byte[] Content { get; set; } = content;

    public DateTime CreationTimeUtc { get; set; } = creationTimeUtc;

    public DateTime LastWriteTimeUtc { get; set; } = lastWriteTimeUtc;
}
