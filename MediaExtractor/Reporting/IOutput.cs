namespace MediaExtractor.Reporting;

/// <summary>Where user-facing messages go (the console in production, a buffer in tests).</summary>
public interface IOutput
{
    void Info(string message);

    void Warning(string message);

    void Error(string message);
}
