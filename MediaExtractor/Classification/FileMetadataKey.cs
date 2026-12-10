namespace MediaExtractor.Classification;

/// <summary>
/// Identifies a file by its metadata: file name (case-insensitive), size and last-write time.
/// Used to recognize known and ignored files without hashing them.
/// </summary>
public readonly record struct FileMetadataKey(string FileName, long Size, DateTime ModifiedUtc)
{
    public bool Equals(FileMetadataKey other) =>
        Size == other.Size
        && ModifiedUtc == other.ModifiedUtc
        && StringComparer.OrdinalIgnoreCase.Equals(FileName, other.FileName);

    public override int GetHashCode() =>
        HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(FileName), Size, ModifiedUtc);
}
