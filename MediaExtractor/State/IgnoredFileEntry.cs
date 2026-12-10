using System.Text.Json.Serialization;
using MediaExtractor.Hashing;

namespace MediaExtractor.State;

/// <summary>An entry of ignored_files.json: a file that is intentionally not backed up.</summary>
public sealed class IgnoredFileEntry
{
    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string Extension { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime? CreatedUtc { get; set; }

    public DateTime ModifiedUtc { get; set; }

    public DateTime AddedUtc { get; set; }

    public static IgnoredFileEntry From(HashedFile file, DateTime addedUtc) => new()
    {
        Sha256 = file.Sha256,
        FileName = file.File.FileName,
        Extension = file.File.Extension,
        Size = file.File.Size,
        CreatedUtc = file.File.CreatedUtc,
        ModifiedUtc = file.File.ModifiedUtc,
        AddedUtc = addedUtc,
    };
}
