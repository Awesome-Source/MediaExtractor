using MediaExtractor.Scanning;

namespace MediaExtractor.Reporting;

/// <summary>Groups files by extension, sorted by count (descending), then by extension.</summary>
public static class ExtensionBreakdown
{
    public static IReadOnlyList<ExtensionCount> Build(IEnumerable<ScannedFile> files) =>
        files
            .GroupBy(f => f.Extension, StringComparer.Ordinal)
            .Select(g => new ExtensionCount(g.Key, g.Count(), g.Sum(f => f.Size)))
            .OrderByDescending(e => e.Count)
            .ThenBy(e => e.Extension, StringComparer.Ordinal)
            .ToList();
}
