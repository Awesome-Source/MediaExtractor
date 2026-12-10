using MediaExtractor.Classification;
using MediaExtractor.Hashing;

namespace MediaExtractor.Copying;

/// <summary>A file to copy, its category and its intended target path (before collision handling).</summary>
public sealed record CopyJob(HashedFile Source, FileCategory Category, string PlannedPath);
