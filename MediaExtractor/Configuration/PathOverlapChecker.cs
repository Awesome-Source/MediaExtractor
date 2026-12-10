using MediaExtractor.Devices;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Configuration;

/// <summary>
/// Checks that the processing directory and the profile state directory do not overlap a
/// source directory (otherwise the tool would copy its own output or state).
/// </summary>
public static class PathOverlapChecker
{
    public static IReadOnlyList<string> FindViolations(
        IReadOnlyList<ResolvedSource> sources,
        string processingDirectory,
        string profileDirectory)
    {
        var violations = new List<string>();
        (string Label, string Directory)[] outputs =
        [
            ("processing_directory", processingDirectory),
            ("profile directory", profileDirectory),
        ];

        // Device sources (mtp://) cannot contain or lie inside a local directory.
        foreach (ResolvedSource source in sources.Where(s => !DevicePath.IsDevicePath(s.Path)))
        {
            foreach ((string label, string directory) in outputs)
            {
                if (PathHelper.Overlaps(directory, source.Path))
                {
                    violations.Add($"{label} '{directory}' and source '{source.Name}' ('{source.Path}') overlap: one lies inside the other.");
                }
            }
        }

        return violations;
    }
}
