using MediaExtractor.Scanning;

namespace MediaExtractor.Classification;

/// <summary>The outcome of <see cref="MetadataPrefilter"/>: files matched by metadata and files left to hash.</summary>
public sealed class MetadataPrefilterResult
{
    /// <summary>Files without a metadata match, in scan order.</summary>
    public List<ScannedFile> ToHash { get; } = [];

    public int KnownCount { get; set; }

    public int IgnoredCount { get; set; }

    public int MatchedCount => KnownCount + IgnoredCount;
}
