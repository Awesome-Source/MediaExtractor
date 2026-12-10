namespace MediaExtractor.Classification;

/// <summary>The state lookups the classifier needs.</summary>
public interface IClassificationLookup
{
    bool IsIgnored(string sha256);

    bool IsKnown(string sha256);

    /// <summary>Case-insensitive match against the file names of known entries.</summary>
    bool IsKnownFileName(string fileName);

    /// <summary>The hash of a known entry with the same name, size and last-write time; null if there is none.</summary>
    string? FindKnownHash(FileMetadataKey key);

    /// <summary>True if an ignored entry has the same name, size and last-write time.</summary>
    bool IsIgnoredByMetadata(FileMetadataKey key);
}
