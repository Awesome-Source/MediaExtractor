namespace MediaExtractor.Copying;

/// <summary>Where a file goes, and whether a file with the same content is already there.</summary>
public sealed record TargetResolution(string TargetPath, bool AlreadyPresent);
