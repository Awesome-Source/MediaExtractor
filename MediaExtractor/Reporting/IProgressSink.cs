namespace MediaExtractor.Reporting;

/// <summary>Receives progress updates of long-running file operations.</summary>
public interface IProgressSink
{
    void Report(ProgressSnapshot snapshot);
}
