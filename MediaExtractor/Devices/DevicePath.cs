namespace MediaExtractor.Devices;

/// <summary>
/// Paths of portable devices (phones over MTP) that have no drive letter, written as
/// <c>mtp://&lt;device&gt;/&lt;storage&gt;/&lt;folder&gt;/…</c>. The segments are the names Windows
/// Explorer shows below "This PC". Segments are compared case-insensitively.
/// </summary>
public static class DevicePath
{
    public const string Prefix = "mtp://";

    private static readonly char[] Separators = ['/', '\\'];

    public static bool IsDevicePath(string path) =>
        path.TrimStart().StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns the canonical form <c>mtp://A/B/C</c> (prefix in lower case, "/" separators, no empty segments).</summary>
    public static string Normalize(string path) => Prefix + string.Join('/', Segments(path));

    /// <summary>The segments after the prefix: device, storage, folders, file.</summary>
    public static IReadOnlyList<string> Segments(string path)
    {
        string trimmed = path.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"'{path}' is not a device path (it must start with {Prefix}).", nameof(path));
        }

        return trimmed[Prefix.Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Appends <paramref name="name"/> to the device directory <paramref name="directory"/>.</summary>
    public static string Combine(string directory, string name) =>
        directory.EndsWith('/') ? directory + name : directory + "/" + name;
}
