namespace MediaExtractor.Tests.Support;

/// <summary>
/// Paths used by tests. They exist only inside an <see cref="InMemoryFileSystem"/> and are fully
/// qualified, so resolving them never consults the physical temp folder, current directory or drive.
/// </summary>
internal static class TestPaths
{
    public static string Root { get; } = OperatingSystem.IsWindows() ? @"V:\MediaExtractorTests" : "/MediaExtractorTests";

    /// <summary>A path below <see cref="Root"/>.</summary>
    public static string Combine(params string[] parts) => Path.Combine(Root, Path.Combine(parts));
}
