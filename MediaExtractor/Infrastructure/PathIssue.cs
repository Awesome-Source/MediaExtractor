namespace MediaExtractor.Infrastructure;

/// <summary>A path that could not be read, with the reason.</summary>
public sealed record PathIssue(string Path, string Message);
