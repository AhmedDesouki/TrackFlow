using FluentAssertions;
using TrackFlow.Application.Dashboard;

namespace TrackFlow.Application.Tests.Common;

public sealed class LocalCalendarTests
{
    [Fact]
    public void TodayIn_UTC_SameDay()
    {
        var utc = new DateTimeOffset(2026, 5, 22, 23, 30, 0, TimeSpan.Zero);
        LocalCalendar.TodayIn("UTC", utc).Should().Be(new DateOnly(2026, 5, 22));
    }

    [Fact]
    public void TodayIn_NewYork_PreviousDay_When_UTC_Is_Early_Morning()
    {
        // EDT = UTC-4; 03:30 UTC → 23:30 EDT previous day
        var utc = new DateTimeOffset(2026, 5, 23, 3, 30, 0, TimeSpan.Zero);
        LocalCalendar.TodayIn("America/New_York", utc).Should().Be(new DateOnly(2026, 5, 22));
    }

    [Fact]
    public void TodayIn_Sydney_NextDay_When_UTC_Is_Afternoon()
    {
        // AEST = UTC+10; 18:00 UTC → 04:00 next day in Sydney
        var utc = new DateTimeOffset(2026, 5, 22, 18, 0, 0, TimeSpan.Zero);
        LocalCalendar.TodayIn("Australia/Sydney", utc).Should().Be(new DateOnly(2026, 5, 23));
    }

    [Fact]
    public void TodayIn_BogusZone_FallsBackToUtc()
    {
        var utc = new DateTimeOffset(2026, 5, 22, 12, 0, 0, TimeSpan.Zero);
        LocalCalendar.TodayIn("Bogus/Zone", utc).Should().Be(new DateOnly(2026, 5, 22));
    }

    [Fact]
    public void WeekStartIn_UTC_ReturnsMonday()
    {
        // 2026-05-22 is a Friday; the Monday of that week is 2026-05-18
        var utc = DateTimeOffset.Parse("2026-05-22T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        LocalCalendar.WeekStartIn("UTC", utc).Should().Be(new DateOnly(2026, 5, 18));
    }

    [Fact]
    public void WeekStartIn_Sunday_Returns6DaysBack()
    {
        // 2026-05-24 is a Sunday; Monday 6 days back is 2026-05-18
        var utc = DateTimeOffset.Parse("2026-05-24T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        LocalCalendar.WeekStartIn("UTC", utc).Should().Be(new DateOnly(2026, 5, 18));
    }

    [Fact]
    public void ToUtcRange_NewYork_EDT()
    {
        // EDT = UTC-4; midnight on 2026-05-22 local = 04:00 UTC; end = 2026-05-23T04:00 UTC
        var (start, end) = LocalCalendar.ToUtcRange(new DateOnly(2026, 5, 22), "America/New_York");
        start.Should().Be(DateTimeOffset.Parse("2026-05-22T04:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        end.Should().Be(DateTimeOffset.Parse("2026-05-23T04:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ToUtcRange_DstSpringForward_DoesNotThrow()
    {
        // 2026-03-08 is the US DST spring-forward day
        var act = () => LocalCalendar.ToUtcRange(new DateOnly(2026, 3, 8), "America/New_York");
        act.Should().NotThrow();
    }

    [Fact]
    public void ToUtcRange_DstFallBack_ReturnsLongerDay()
    {
        // 2026-11-01 is the US DST fall-back day (25-hour day)
        var (start, end) = LocalCalendar.ToUtcRange(new DateOnly(2026, 11, 1), "America/New_York");
        var hours = (end - start).TotalHours;
        hours.Should().Be(25);
    }
}
