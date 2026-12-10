using MediaExtractor.Infrastructure;

namespace MediaExtractor.Reporting;

/// <summary>Runs the numbered steps of a command, printing a header and the elapsed time of each.</summary>
public sealed class StepTracker(IOutput output, TimeProvider timeProvider, int totalSteps)
{
    public const string Indent = "       ";

    private readonly List<StepTiming> timings = [];

    /// <summary>Timings of the steps finished so far.</summary>
    public IReadOnlyList<StepTiming> Timings => timings;

    public T Run<T>(int number, string title, Func<T> action)
    {
        output.Info($"[{number}/{totalSteps}] {title} …");
        long start = timeProvider.GetTimestamp();
        try
        {
            T result = action();
            Complete(number, title, start, "done in");
            return result;
        }
        catch
        {
            Complete(number, title, start, "aborted after");
            throw;
        }
    }

    public void Run(int number, string title, Action action) =>
        Run(number, title, () =>
        {
            action();
            return true;
        });

    private void Complete(int number, string title, long start, string verb)
    {
        TimeSpan elapsed = timeProvider.GetElapsedTime(start);
        timings.Add(new StepTiming(number, title, elapsed));
        output.Info($"{Indent}{verb} {DisplayFormat.Duration(elapsed)}");
    }
}
