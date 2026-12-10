using MediaExtractor.Scanning;

namespace MediaExtractor.Hashing;

/// <summary>A scanned file together with its content hash.</summary>
public sealed record HashedFile(ScannedFile File, string Sha256);
