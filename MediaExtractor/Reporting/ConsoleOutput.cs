namespace MediaExtractor.Reporting;

/// <summary>Writes messages to the console; warnings in yellow, errors in red on standard error.</summary>
public sealed class ConsoleOutput : IOutput
{
    private readonly Lock gate = new();

    public void Info(string message)
    {
        lock (gate)
        {
            Console.Out.WriteLine(message);
        }
    }

    public void Warning(string message) => WriteColored(Console.Out, ConsoleColor.Yellow, "WARNING: " + message);

    public void Error(string message) => WriteColored(Console.Error, ConsoleColor.Red, "ERROR: " + message);

    private void WriteColored(TextWriter writer, ConsoleColor color, string message)
    {
        lock (gate)
        {
            ConsoleColor previous = Console.ForegroundColor;
            Console.ForegroundColor = color;
            writer.WriteLine(message);
            Console.ForegroundColor = previous;
        }
    }
}
