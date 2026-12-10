namespace MediaExtractor.Classification;

/// <summary>Pure classification of a source file (section 4 / 6.6 of the specification).</summary>
public static class FileClassifier
{
    /// <summary>
    /// Classifies a file by its metadata alone, without hashing. Returns Ignored or Known when the
    /// name, size and last-write time match a state entry (a known entry whose hash is also ignored
    /// counts as ignored), and null when the file has to be hashed.
    /// </summary>
    public static FileCategory? ClassifyByMetadata(FileMetadataKey key, IClassificationLookup lookup)
    {
        if (lookup.IsIgnoredByMetadata(key))
        {
            return FileCategory.Ignored;
        }

        if (lookup.FindKnownHash(key) is { } sha256)
        {
            return lookup.IsIgnored(sha256) ? FileCategory.Ignored : FileCategory.Known;
        }

        return null;
    }

    /// <summary>
    /// Classifies in this order: ignored, known, changed (known file name), new
    /// (modified after the cutoff, or no cutoff), old.
    /// </summary>
    public static FileCategory Classify(
        string sha256,
        string fileName,
        DateTime modifiedUtc,
        IClassificationLookup lookup,
        DateTime? cutoffUtc)
    {
        if (lookup.IsIgnored(sha256))
        {
            return FileCategory.Ignored;
        }

        if (lookup.IsKnown(sha256))
        {
            return FileCategory.Known;
        }

        if (lookup.IsKnownFileName(fileName))
        {
            return FileCategory.Changed;
        }

        return cutoffUtc is null || modifiedUtc > cutoffUtc.Value
            ? FileCategory.New
            : FileCategory.Old;
    }
}
