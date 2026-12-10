using System.Globalization;

namespace MediaExtractor.Infrastructure;

/// <summary>Culture-invariant formatting of counts, sizes, durations and timestamps for console and report text.</summary>
public static class DisplayFormat
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly string[] SizeUnits = ["B", "KB", "MB", "GB", "TB"];

    public static string Count(long value) => value.ToString("N0", Invariant);

    public static string Bytes(long bytes)
    {
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < SizeUnits.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0
            ? bytes.ToString(Invariant) + " B"
            : value.ToString("0.0", Invariant) + " " + SizeUnits[unit];
    }

    /// <summary>Formats a duration as hh:mm:ss.f, e.g. 00:01:12.4.</summary>
    public static string Duration(TimeSpan duration) =>
        string.Create(Invariant, $"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}.{duration.Milliseconds / 100}");

    public static string Percent(long done, long total) =>
        (total == 0 ? 100.0 : done * 100.0 / total).ToString("0.0", Invariant) + " %";

    public static string Rate(long bytes, TimeSpan elapsed) =>
        (elapsed.TotalSeconds <= 0 ? 0 : bytes / 1024.0 / 1024.0 / elapsed.TotalSeconds).ToString("0.0", Invariant) + " MB/s";

    public static string Timestamp(DateTime? utc) =>
        utc is null ? "none" : utc.Value.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", Invariant);

    /// <summary>A timestamp with full tick precision, for comparing modification times exactly.</summary>
    public static string PreciseTimestamp(DateTime? utc) =>
        utc is null ? "none" : utc.Value.ToString("yyyy-MM-dd HH:mm:ss.fffffff 'UTC'", Invariant);
}
