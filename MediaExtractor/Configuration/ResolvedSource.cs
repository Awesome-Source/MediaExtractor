namespace MediaExtractor.Configuration;

/// <summary>A validated source directory with its absolute path.</summary>
public sealed record ResolvedSource(string Name, string Path);
