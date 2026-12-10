using System.Text.RegularExpressions;

namespace MediaExtractor.Configuration;

/// <summary>Validates names from config.json that are used as folder names (source and profile names).</summary>
public static class SafeName
{
    private static readonly Regex Pattern = new("^[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.CultureInvariant);

    public const string Description = "a short label of letters, digits, '.', '_' or '-' (used as a folder name)";

    public static bool IsValid(string? name) =>
        !string.IsNullOrWhiteSpace(name) && Pattern.IsMatch(name) && !name.EndsWith('.');
}
