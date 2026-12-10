namespace MediaExtractor.Infrastructure;

/// <summary>An error that aborts the current command with exit code 2.</summary>
public sealed class FatalException(string message) : Exception(message);
