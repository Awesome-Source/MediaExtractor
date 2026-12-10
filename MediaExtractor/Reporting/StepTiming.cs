namespace MediaExtractor.Reporting;

/// <summary>The duration of one step of a command.</summary>
public sealed record StepTiming(int Number, string Title, TimeSpan Duration);
