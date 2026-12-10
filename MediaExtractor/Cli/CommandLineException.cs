namespace MediaExtractor.Cli;

/// <summary>Invalid command line arguments.</summary>
public sealed class CommandLineException(string message) : Exception(message);
