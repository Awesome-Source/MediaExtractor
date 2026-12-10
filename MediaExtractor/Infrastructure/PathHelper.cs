namespace MediaExtractor.Infrastructure;

/// <summary>Path resolution and containment checks.</summary>
public static class PathHelper
{
    /// <summary>Paths are compared case-insensitively on Windows and macOS, case-sensitively elsewhere.</summary>
    public static StringComparison PathComparison { get; } =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Resolves a possibly relative path against <paramref name="baseDirectory"/>.</summary>
    public static string Resolve(string path, string baseDirectory) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, baseDirectory));

    /// <summary>True if <paramref name="path"/> equals <paramref name="container"/> or lies inside it.</summary>
    public static bool IsSameOrInside(string path, string container)
    {
        string normalizedPath = WithTrailingSeparator(Path.GetFullPath(path));
        string normalizedContainer = WithTrailingSeparator(Path.GetFullPath(container));
        return normalizedPath.StartsWith(normalizedContainer, PathComparison);
    }

    /// <summary>True if one path equals the other or lies inside it.</summary>
    public static bool Overlaps(string first, string second) =>
        IsSameOrInside(first, second) || IsSameOrInside(second, first);

    private static string WithTrailingSeparator(string path) =>
        Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
}
