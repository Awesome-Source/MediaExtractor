namespace MediaExtractor.Copying;

/// <summary>A source file whose unknown content already occurred earlier in the same run (not copied again).</summary>
public sealed record DuplicateFile(string SourcePath, string FirstOccurrencePath, string Sha256);
