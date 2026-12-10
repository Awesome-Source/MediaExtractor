using MediaExtractor.Reporting;

namespace MediaExtractor.Tests.Support;

/// <summary>
/// Records progress updates. If <see cref="CancelAfterFirstCopy"/> is set, it is cancelled as
/// soon as the first file has been copied (simulates Ctrl+C during the copy step).
/// </summary>
internal sealed class RecordingProgressSink : IProgressSink
{
    private readonly Lock gate = new();

    public List<ProgressSnapshot> Snapshots { get; } = [];

    public CancellationTokenSource? CancelAfterFirstCopy { get; set; }

    public void Report(ProgressSnapshot snapshot)
    {
        lock (gate)
        {
            Snapshots.Add(snapshot);
        }

        if (CancelAfterFirstCopy is not null && snapshot.Label == ProgressLabels.Copying && snapshot.Done >= 1)
        {
            CancelAfterFirstCopy.Cancel();
        }
    }
}
