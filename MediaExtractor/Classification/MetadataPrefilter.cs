using MediaExtractor.Scanning;

namespace MediaExtractor.Classification;

/// <summary>
/// Sorts out source files whose name, size and last-write time match a known or ignored entry,
/// so that only the remaining files have to be hashed.
/// </summary>
public static class MetadataPrefilter
{
    public static MetadataPrefilterResult Split(IReadOnlyList<ScannedFile> files, IClassificationLookup lookup)
    {
        var result = new MetadataPrefilterResult();
        foreach (ScannedFile file in files)
        {
            var key = new FileMetadataKey(file.FileName, file.Size, file.ModifiedUtc);
            switch (FileClassifier.ClassifyByMetadata(key, lookup))
            {
                case FileCategory.Known:
                    result.KnownCount++;
                    break;
                case FileCategory.Ignored:
                    result.IgnoredCount++;
                    break;
                default:
                    result.ToHash.Add(file);
                    break;
            }
        }

        return result;
    }
}
