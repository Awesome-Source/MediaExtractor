namespace MediaExtractor.Copying;

/// <summary>The planned target path was taken by a file with different content, so another name was used.</summary>
public sealed record NameCollision(string SourcePath, string PlannedPath, string ActualPath);
