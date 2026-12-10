using System.Globalization;

namespace MediaExtractor.Infrastructure;

/// <summary>Finds names for new files that never collide with existing ones (suffix _2, _3, …).</summary>
public static class UniqueFileName
{
    /// <summary>Formats a local time as yyyy_MM_dd__HH_mm_ss, used for backup and report names.</summary>
    public static string Timestamp(DateTimeOffset localTime) =>
        localTime.ToString("yyyy_MM_dd__HH_mm_ss", CultureInfo.InvariantCulture);

    /// <summary>Returns directory/baseName+extension, or with _2, _3, … appended to the base name if taken.</summary>
    public static string FindFree(IFileSystem fileSystem, string directory, string baseName, string extension) =>
        Path.Combine(directory, FindFreeBaseName(fileSystem, directory, baseName, [extension]) + extension);

    /// <summary>Returns a base name for which no file exists with any of the given extensions.</summary>
    public static string FindFreeBaseName(IFileSystem fileSystem, string directory, string baseName, IReadOnlyList<string> extensions)
    {
        string candidate = baseName;
        for (int suffix = 2; IsTaken(fileSystem, directory, candidate, extensions); suffix++)
        {
            candidate = $"{baseName}_{suffix}";
        }

        return candidate;
    }

    private static bool IsTaken(IFileSystem fileSystem, string directory, string baseName, IReadOnlyList<string> extensions) =>
        extensions.Any(extension =>
        {
            string path = Path.Combine(directory, baseName + extension);
            return fileSystem.FileExists(path) || fileSystem.DirectoryExists(path);
        });
}
