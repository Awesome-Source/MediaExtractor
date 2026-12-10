using Microsoft.Extensions.FileSystemGlobbing;

namespace MediaExtractor.Scanning;

/// <summary>Applies the exclude_patterns glob patterns (case-insensitive) to paths relative to a source directory.</summary>
public sealed class ExcludeFilter
{
    private static readonly string MatchRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "exclude-root"));

    private readonly Matcher? matcher;

    public ExcludeFilter(IEnumerable<string> patterns)
    {
        List<string> excludes = patterns.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        if (excludes.Count == 0)
        {
            return;
        }

        matcher = new Matcher(StringComparison.OrdinalIgnoreCase);
        matcher.AddInclude("**/*");
        foreach (string pattern in excludes)
        {
            matcher.AddExclude(pattern);
        }
    }

    /// <summary>A filter that excludes nothing.</summary>
    public static ExcludeFilter None { get; } = new([]);

    /// <param name="relativePath">The file path relative to the scanned source directory.</param>
    public bool IsExcluded(string relativePath)
    {
        if (matcher is null)
        {
            return false;
        }

        // The matcher resolves relative file paths against the current directory, so pass full paths
        // below a fixed root. Matching is purely textual, so the root does not have to exist and the
        // source may be any kind of path (including mtp://).
        return !matcher.Match(MatchRoot, Path.Combine(MatchRoot, relativePath)).HasMatches;
    }
}
