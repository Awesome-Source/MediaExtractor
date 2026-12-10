namespace MediaExtractor.Reporting;

/// <summary>
/// Counts processed files of one operation and reports every <c>interval</c> files and once
/// at the end. Thread-safe, so it can be used by parallel hashing.
/// </summary>
public sealed class ProgressTracker
{
    private readonly Lock gate = new();
    private readonly string label;
    private readonly long totalFiles;
    private readonly int interval;
    private readonly IProgressSink sink;
    private readonly TimeProvider timeProvider;
    private readonly long startTimestamp;
    private long doneFiles;
    private long doneBytes;

    public ProgressTracker(string label, long totalFiles, int interval, IProgressSink sink, TimeProvider timeProvider)
    {
        this.label = label;
        this.totalFiles = totalFiles;
        this.interval = Math.Max(1, interval);
        this.sink = sink;
        this.timeProvider = timeProvider;
        startTimestamp = timeProvider.GetTimestamp();
    }

    public void FileCompleted(long bytes)
    {
        ProgressSnapshot? snapshot = null;
        lock (gate)
        {
            doneFiles++;
            doneBytes += bytes;
            if (doneFiles % interval == 0 && doneFiles < totalFiles)
            {
                snapshot = CreateSnapshot(isFinal: false);
            }
        }

        if (snapshot is { } update)
        {
            sink.Report(update);
        }
    }

    public void Finish()
    {
        ProgressSnapshot snapshot;
        lock (gate)
        {
            snapshot = CreateSnapshot(isFinal: true);
        }

        sink.Report(snapshot);
    }

    private ProgressSnapshot CreateSnapshot(bool isFinal) =>
        new(label, doneFiles, totalFiles, doneBytes, timeProvider.GetElapsedTime(startTimestamp), isFinal);
}
