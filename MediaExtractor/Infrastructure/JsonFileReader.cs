using System.Text.Json;

namespace MediaExtractor.Infrastructure;

/// <summary>Reads a JSON file and turns every failure into a <see cref="FatalException"/> naming the file and the reason.</summary>
public static class JsonFileReader
{
    public static T Read<T>(IFileSystem fileSystem, string path) where T : class
    {
        string fileName = Path.GetFileName(path);
        if (!fileSystem.FileExists(path))
        {
            throw new FatalException($"{fileName} not found at '{path}'. Run 'mediaextractor init <profile>' to create the missing files.");
        }

        string text;
        try
        {
            text = fileSystem.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new FatalException($"{fileName} could not be read: {ex.Message}");
        }

        try
        {
            return JsonSerializer.Deserialize<T>(text, JsonDefaults.Options)
                ?? throw new FatalException($"{fileName} could not be parsed: the file contains only 'null'.");
        }
        catch (JsonException ex)
        {
            string position = ex.LineNumber is long line
                ? $" (line {line + 1}, position {(ex.BytePositionInLine ?? 0) + 1})"
                : string.Empty;
            throw new FatalException($"{fileName} could not be parsed{position}: {ex.Message}");
        }
    }
}
