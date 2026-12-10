using MediaExtractor.Classification;

namespace MediaExtractor.State;

/// <summary>
/// The in-memory form of both state files: known and ignored entries keyed by SHA-256,
/// plus a case-insensitive lookup of known entries by file name (used to detect changed files) and lookups
/// by name, size and last-write time (used to skip hashing).
/// </summary>
public sealed class FileStateIndex : IClassificationLookup
{
    private readonly Dictionary<string, KnownFileEntry> known = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IgnoredFileEntry> ignored = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<KnownFileEntry>> knownByFileName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<FileMetadataKey, string> knownByMetadata = [];
    private readonly HashSet<FileMetadataKey> ignoredByMetadata = [];
    private readonly List<string> duplicateEntries = [];

    public FileStateIndex(KnownFilesDocument knownDocument, IgnoredFilesDocument ignoredDocument)
    {
        LastRunUtc = knownDocument.LastRunUtc;
        foreach (KnownFileEntry entry in knownDocument.Files)
        {
            if (!TryAddKnown(entry))
            {
                duplicateEntries.Add($"{StateFiles.KnownFileName}: {entry.Sha256} ({entry.FileName})");
            }
        }

        foreach (IgnoredFileEntry entry in ignoredDocument.Files)
        {
            if (!TryAddIgnored(entry))
            {
                duplicateEntries.Add($"{StateFiles.IgnoredFileName}: {entry.Sha256} ({entry.FileName})");
            }
        }

        ConflictingHashes = known.Keys.Where(ignored.ContainsKey).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>last_run_utc as loaded from known_files.json.</summary>
    public DateTime? LastRunUtc { get; }

    /// <summary>Hashes listed in both files at load time; they are treated as ignored.</summary>
    public IReadOnlyList<string> ConflictingHashes { get; }

    /// <summary>Entries whose hash appeared more than once in the same file (only the first is kept).</summary>
    public IReadOnlyList<string> DuplicateEntries => duplicateEntries;

    public int KnownCount => known.Count;

    public int IgnoredCount => ignored.Count;

    /// <summary>The latest last-write time among all known entries; null if nothing is known.</summary>
    public DateTime? NewestKnownModifiedUtc => known.Values.Max(e => (DateTime?)e.ModifiedUtc);

    public bool IsIgnored(string sha256) => ignored.ContainsKey(sha256);

    public bool IsKnown(string sha256) => known.ContainsKey(sha256);

    public bool IsKnownFileName(string fileName) => knownByFileName.ContainsKey(fileName);

    /// <summary>The known entries with this file name (case-insensitive), as a snapshot.</summary>
    public IReadOnlyList<KnownFileEntry> KnownEntriesWithFileName(string fileName) =>
        knownByFileName.TryGetValue(fileName, out List<KnownFileEntry>? entries) ? entries.ToList() : [];

    public string? FindKnownHash(FileMetadataKey key) => knownByMetadata.GetValueOrDefault(key);

    public bool IsIgnoredByMetadata(FileMetadataKey key) => ignoredByMetadata.Contains(key);

    /// <summary>Adds an entry unless its hash is already known. Returns true if added.</summary>
    public bool TryAddKnown(KnownFileEntry entry)
    {
        if (!known.TryAdd(entry.Sha256, entry))
        {
            return false;
        }

        if (!knownByFileName.TryGetValue(entry.FileName, out List<KnownFileEntry>? sameName))
        {
            sameName = [];
            knownByFileName.Add(entry.FileName, sameName);
        }

        sameName.Add(entry);
        knownByMetadata.TryAdd(new FileMetadataKey(entry.FileName, entry.Size, entry.ModifiedUtc), entry.Sha256);
        return true;
    }

    /// <summary>Adds an entry unless its hash is already ignored. Returns true if added.</summary>
    public bool TryAddIgnored(IgnoredFileEntry entry)
    {
        if (!ignored.TryAdd(entry.Sha256, entry))
        {
            return false;
        }

        ignoredByMetadata.Add(new FileMetadataKey(entry.FileName, entry.Size, entry.ModifiedUtc));
        return true;
    }

    public KnownFilesDocument ToKnownDocument(DateTime? lastRunUtc) => new()
    {
        LastRunUtc = lastRunUtc,
        Files = known.Values.ToList(),
    };

    public IgnoredFilesDocument ToIgnoredDocument() => new()
    {
        Files = ignored.Values.ToList(),
    };
}
