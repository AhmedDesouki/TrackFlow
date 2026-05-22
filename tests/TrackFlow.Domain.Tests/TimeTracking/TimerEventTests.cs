using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.TimeTracking;

public sealed class TimerEventTests
{
    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private static readonly DateTimeOffset Now = new(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FixedClock(Now);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void LogStart_HappyPath_ProducesCorrectKindAndTimestamps()
    {
        var ev = TimerEvent.LogStart(UserId, null, null, false, null, "", Clock);

        ev.Kind.Should().Be(TimerEventKind.Start);
        ev.OccurredAt.Should().Be(Now);
        ev.Id.Should().NotBe(Guid.Empty);
        ev.Timestamps.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public void LogStop_HappyPath_ProducesCorrectKind()
    {
        var ev = TimerEvent.LogStop(UserId, null, null, false, null, "", Clock);

        ev.Kind.Should().Be(TimerEventKind.Stop);
        ev.OccurredAt.Should().Be(Now);
        ev.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void LogStart_EmptyUserId_Throws_DomainException() =>
        FluentActions.Invoking(() => TimerEvent.LogStart(Guid.Empty, null, null, false, null, "", Clock))
            .Should().Throw<DomainException>();

    [Fact]
    public void Description_2001Chars_Throws_DomainException()
    {
        var longDesc = new string('x', 2001);
        FluentActions.Invoking(() => TimerEvent.LogStart(UserId, null, null, false, null, longDesc, Clock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void Description_2000Chars_IsAccepted()
    {
        var maxDesc = new string('x', 2000);
        var ev = TimerEvent.LogStart(UserId, null, null, false, null, maxDesc, Clock);
        ev.Description.Should().HaveLength(2000);
    }

    [Fact]
    public void Description_Null_BecomesEmptyString()
    {
        var ev = TimerEvent.LogStart(UserId, null, null, false, null, null!, Clock);
        ev.Description.Should().Be("");
    }

    [Fact]
    public void Description_WithPadding_IsTrimmed()
    {
        var ev = TimerEvent.LogStart(UserId, null, null, false, null, "  hello  ", Clock);
        ev.Description.Should().Be("hello");
    }

    [Fact]
    public void Clock_Null_Throws_ArgumentNullException() =>
        FluentActions.Invoking(() => TimerEvent.LogStart(UserId, null, null, false, null, "", null!))
            .Should().Throw<ArgumentNullException>();

    [Fact]
    public void HourlyRate_NonNull_IsPreserved()
    {
        var rate = new Money(95m, "USD");
        var ev = TimerEvent.LogStart(UserId, null, null, true, rate, "", Clock);
        ev.HourlyRate.Should().Be(rate);
    }
}
