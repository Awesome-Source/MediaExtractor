namespace MediaExtractor.Copying;

/// <summary>The outcome of one copy job.</summary>
/// <param name="TargetPath">The actual target path; null if none was determined.</param>
/// <param name="Error">The reason for <see cref="CopyStatus.Failed"/>.</param>
public sealed record CopyResult(CopyJob Job, CopyStatus Status, string? TargetPath, string? Error);
