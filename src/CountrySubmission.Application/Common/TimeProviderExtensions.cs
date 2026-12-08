namespace CountrySubmission.Application.Common;

internal static class TimeProviderExtensions
{
    /// <summary>
    /// Current UTC time at PostgreSQL's microsecond precision, so the value returned by a command is identical to
    /// the one read back later.
    /// </summary>
    public static DateTimeOffset GetUtcNowInMicroseconds(this TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
