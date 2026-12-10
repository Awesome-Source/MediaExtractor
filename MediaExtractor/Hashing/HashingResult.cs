using MediaExtractor.Infrastructure;

namespace MediaExtractor.Hashing;

/// <summary>The outcome of hashing a list of files.</summary>
public sealed class HashingResult
{
    /// <summary>Successfully hashed files, in the order of the input list.</summary>
    public required IReadOnlyList<HashedFile> Files { get; init; }

    /// <summary>Files that could not be read.</summary>
    public required IReadOnlyList<PathIssue> Failures { get; init; }
}
