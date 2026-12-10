using System.Text.Json.Serialization;
using MediaExtractor.Hashing;

namespace MediaExtractor.State;

/// <summary>An entry of known_files.json: a file that has already been extracted or archived.</summary>
public sealed class KnownFileEntry
{
    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string Extension { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime? CreatedUtc { get; set; }

    public DateTime ModifiedUtc { get; set; }

    public DateTime FirstSeenUtc { get; set; }

    public static KnownFileEntry From(HashedFile file, DateTime firstSeenUtc) => new()
    {
        Sha256 = file.Sha256,
        FileName = file.File.FileName,
        Extension = file.File.Extension,
        Size = file.File.Size,
        CreatedUtc = file.File.CreatedUtc,
        ModifiedUtc = file.File.ModifiedUtc,
        FirstSeenUtc = firstSeenUtc,
    };
}
