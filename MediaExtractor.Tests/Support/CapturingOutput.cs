using MediaExtractor.Reporting;

namespace MediaExtractor.Tests.Support;

/// <summary>Collects all output lines in memory.</summary>
internal sealed class CapturingOutput : IOutput
{
    private readonly Lock gate = new();
    private readonly List<string> lines = [];

    public string Text
    {
        get
        {
            lock (gate)
            {
                return string.Join(Environment.NewLine, lines);
            }
        }
    }

    public void Info(string message) => Add(message);

    public void Warning(string message) => Add("WARNING: " + message);

    public void Error(string message) => Add("ERROR: " + message);

    private void Add(string line)
    {
        lock (gate)
        {
            lines.Add(line);
        }
    }
}
