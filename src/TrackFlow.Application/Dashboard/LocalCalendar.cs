namespace TrackFlow.Application.Dashboard;

public static class LocalCalendar
{
    public static DateOnly TodayIn(string ianaTz, DateTimeOffset utcNow)
    {
        var tz = FindZone(ianaTz);
        var local = TimeZoneInfo.ConvertTime(utcNow, tz);
        return DateOnly.FromDateTime(local.DateTime);
    }

    public static DateOnly WeekStartIn(string ianaTz, DateTimeOffset utcNow)
    {
        var today = TodayIn(ianaTz, utcNow);
        // Monday-anchored: DayOfWeek.Monday == 1 → subtract 0; Sunday == 0 → subtract 6
        var daysBack = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-daysBack);
    }

    public static (DateTimeOffset startUtc, DateTimeOffset endExclusiveUtc) ToUtcRange(
        DateOnly localDate, string ianaTz)
    {
        var tz = FindZone(ianaTz);

        var startUtc = ConvertMidnightToUtc(localDate, tz);
        var endUtc   = ConvertMidnightToUtc(localDate.AddDays(1), tz);

        return (startUtc, endUtc);
    }

    private static TimeZoneInfo FindZone(string ianaTz)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(ianaTz); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
        catch (InvalidTimeZoneException)  { return TimeZoneInfo.Utc; }
    }

    private static DateTimeOffset ConvertMidnightToUtc(DateOnly date, TimeZoneInfo tz)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        try
        {
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(midnight, tz));
        }
        catch (ArgumentException)
        {
            // Spring-forward gap: the local midnight is non-existent — advance by 1 hour and retry.
            var adjusted = midnight.AddHours(1);
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(adjusted, tz));
        }
    }
}
