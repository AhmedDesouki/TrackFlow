using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.ValueObjects;

public sealed class TimestampsTests
{
    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 5, 13, 12, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public void New_WithFakeClock_SetsBothTimestampsToClockUtcNow()
    {
        var clock = new FakeClock();
        var ts = Timestamps.New(clock);

        ts.CreatedAt.Should().Be(clock.UtcNow);
        ts.UpdatedAt.Should().Be(clock.UtcNow);
        ts.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void New_WithNullClock_Throws()
    {
        var act = () => Timestamps.New(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Touch_WhenDeleted_Throws()
    {
        var clock = new FakeClock();
        var ts = Timestamps.New(clock);
        var deleted = ts.MarkDeleted(clock);

        var act = () => deleted.Touch(clock);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void MarkDeleted_SetsIsDeletedTrueAndUpdatesUpdatedAt()
    {
        var clock = new FakeClock();
        var ts = Timestamps.New(clock);
        clock.UtcNow = clock.UtcNow.AddHours(1);

        var deleted = ts.MarkDeleted(clock);

        deleted.IsDeleted.Should().BeTrue();
        deleted.UpdatedAt.Should().Be(clock.UtcNow);
        deleted.CreatedAt.Should().Be(ts.CreatedAt);
    }

    [Fact]
    public void MarkDeleted_Twice_Throws()
    {
        var clock = new FakeClock();
        var ts = Timestamps.New(clock);
        var deleted = ts.MarkDeleted(clock);

        var act = () => deleted.MarkDeleted(clock);
        act.Should().Throw<InvalidOperationException>();
    }
}
