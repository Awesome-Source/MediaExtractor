namespace MediaExtractor.Tests.Support;

/// <summary>A clock with a fixed, settable UTC time; local time is UTC for deterministic file names.</summary>
internal sealed class FakeTimeProvider(DateTime utcNow) : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
