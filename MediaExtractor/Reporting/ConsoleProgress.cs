using MediaExtractor.Infrastructure;

namespace MediaExtractor.Reporting;

/// <summary>Prints progress lines such as "Hashing source files: 1,300 / 12,450 (10.4 %) – 48.2 MB/s".</summary>
public sealed class ConsoleProgress(IOutput output) : IProgressSink
{
    public void Report(ProgressSnapshot snapshot) =>
        output.Info(
            $"       {snapshot.Label}: {DisplayFormat.Count(snapshot.Done)} / {DisplayFormat.Count(snapshot.Total)} " +
            $"({DisplayFormat.Percent(snapshot.Done, snapshot.Total)}) – {DisplayFormat.Rate(snapshot.Bytes, snapshot.Elapsed)}");
}
