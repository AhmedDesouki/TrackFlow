using FluentAssertions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.ValueObjects;

public sealed class TimeRangeTests
{
    private static readonly DateTimeOffset Base = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_AcceptsValidRange()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        range.StartedAt.Should().Be(Base);
        range.EndedAt.Should().Be(Base.AddHours(1));
    }

    [Fact]
    public void Constructor_ThrowsOnEqualBounds()
    {
        var act = () => new TimeRange(Base, Base);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Constructor_ThrowsOnEndBeforeStart()
    {
        var act = () => new TimeRange(Base, Base.AddSeconds(-1));
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Constructor_NormalizesToUtc()
    {
        var localOffset = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.FromHours(2));
        var range = new TimeRange(localOffset, localOffset.AddHours(1));
        range.StartedAt.Offset.Should().Be(TimeSpan.Zero);
        range.EndedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void DurationSeconds_MatchesElapsedSeconds()
    {
        var range = new TimeRange(Base, Base.AddSeconds(5400));
        range.DurationSeconds.Should().Be(5400);
    }

    [Fact]
    public void OverlapsHalfOpen_ReturnsTrueForOverlap()
    {
        var a = new TimeRange(Base, Base.AddHours(2));
        var b = new TimeRange(Base.AddHours(1), Base.AddHours(3));
        a.OverlapsHalfOpen(b).Should().BeTrue();
    }

    [Fact]
    public void OverlapsHalfOpen_ReturnsFalseForAdjacentRanges()
    {
        var a = new TimeRange(Base, Base.AddHours(1));
        var b = new TimeRange(Base.AddHours(1), Base.AddHours(2));
        a.OverlapsHalfOpen(b).Should().BeFalse();
    }

    [Fact]
    public void OverlapsHalfOpen_ReturnsFalseForNonOverlapping()
    {
        var a = new TimeRange(Base, Base.AddHours(1));
        var b = new TimeRange(Base.AddHours(2), Base.AddHours(3));
        a.OverlapsHalfOpen(b).Should().BeFalse();
    }

    [Fact]
    public void WithEnd_ReturnsNewInstanceWithNewEnd()
    {
        var range = new TimeRange(Base, Base.AddHours(1));
        var updated = range.WithEnd(Base.AddHours(2));
        updated.StartedAt.Should().Be(Base);
        updated.EndedAt.Should().Be(Base.AddHours(2));
        updated.Should().NotBeSameAs(range);
    }
}
