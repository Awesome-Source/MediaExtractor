using MediaExtractor.Infrastructure;

namespace MediaExtractor.State;

/// <summary>Reads and validates known_files.json and ignored_files.json.</summary>
public sealed class StateFileReader(IFileSystem fileSystem)
{
    public KnownFilesDocument ReadKnown(string path)
    {
        KnownFilesDocument document = JsonFileReader.Read<KnownFilesDocument>(fileSystem, path);
        string fileName = Path.GetFileName(path);
        CheckSchemaVersion(fileName, document.SchemaVersion);
        document.Files ??= [];
        for (int i = 0; i < document.Files.Count; i++)
        {
            KnownFileEntry entry = document.Files[i];
            entry.Sha256 = NormalizeSha256(fileName, i, entry.Sha256);
            entry.FileName ??= string.Empty;
            entry.Extension ??= string.Empty;
        }

        return document;
    }

    public IgnoredFilesDocument ReadIgnored(string path)
    {
        IgnoredFilesDocument document = JsonFileReader.Read<IgnoredFilesDocument>(fileSystem, path);
        string fileName = Path.GetFileName(path);
        CheckSchemaVersion(fileName, document.SchemaVersion);
        document.Files ??= [];
        for (int i = 0; i < document.Files.Count; i++)
        {
            IgnoredFileEntry entry = document.Files[i];
            entry.Sha256 = NormalizeSha256(fileName, i, entry.Sha256);
            entry.FileName ??= string.Empty;
            entry.Extension ??= string.Empty;
        }

        return document;
    }

    private static void CheckSchemaVersion(string fileName, int schemaVersion)
    {
        if (schemaVersion != StateFiles.SchemaVersion)
        {
            throw new FatalException($"{fileName}: schema_version must be {StateFiles.SchemaVersion} (found {schemaVersion}).");
        }
    }

    private static string NormalizeSha256(string fileName, int index, string? sha256)
    {
        string value = sha256?.Trim().ToLowerInvariant() ?? string.Empty;
        if (value.Length != 64 || !value.All(char.IsAsciiHexDigit))
        {
            throw new FatalException($"{fileName}: files[{index}] has an invalid sha256 '{sha256}' (expected 64 hex characters).");
        }

        return value;
    }
}
