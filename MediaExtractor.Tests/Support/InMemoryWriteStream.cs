namespace MediaExtractor.Tests.Support;

/// <summary>
/// A writable stream for a file of an <see cref="InMemoryFileSystem"/>. Everything written is
/// stored in the file on <see cref="Flush"/> and on dispose, so partially written files stay visible.
/// </summary>
internal sealed class InMemoryWriteStream(InMemoryFile file, Lock syncRoot, TimeProvider clock) : MemoryStream
{
    private bool disposed;

    public override void Flush()
    {
        base.Flush();
        Commit();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            Commit();
        }

        base.Dispose(disposing);
    }

    private void Commit()
    {
        lock (syncRoot)
        {
            file.Content = ToArray();
            file.LastWriteTimeUtc = clock.GetUtcNow().UtcDateTime;
        }
    }
}
