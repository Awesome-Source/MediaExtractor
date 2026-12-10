namespace MediaExtractor.State;

/// <summary>Schema version and names of the state files (located via <see cref="ProfileStatePaths"/>).</summary>
public static class StateFiles
{
    public const int SchemaVersion = 1;
    public const string KnownFileName = "known_files.json";
    public const string IgnoredFileName = "ignored_files.json";
}
