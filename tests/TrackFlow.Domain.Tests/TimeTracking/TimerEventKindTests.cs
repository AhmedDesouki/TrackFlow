using FluentAssertions;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Domain.Tests.TimeTracking;

public sealed class TimerEventKindTests
{
    [Fact]
    public void ToWire_Start_Returns_timer_start() =>
        TimerEventKind.Start.ToWire().Should().Be("timer-start");

    [Fact]
    public void ToWire_Stop_Returns_timer_stop() =>
        TimerEventKind.Stop.ToWire().Should().Be("timer-stop");

    [Fact]
    public void FromWire_timer_start_Returns_Start() =>
        TimerEventKindExtensions.FromWire("timer-start").Should().Be(TimerEventKind.Start);

    [Fact]
    public void FromWire_timer_stop_Returns_Stop() =>
        TimerEventKindExtensions.FromWire("timer-stop").Should().Be(TimerEventKind.Stop);

    [Fact]
    public void FromWire_Unknown_Throws_ArgumentException() =>
        FluentActions.Invoking(() => TimerEventKindExtensions.FromWire("bogus"))
            .Should().Throw<ArgumentException>();

    [Fact]
    public void RoundTrip_Start() =>
        TimerEventKindExtensions.FromWire(TimerEventKind.Start.ToWire()).Should().Be(TimerEventKind.Start);

    [Fact]
    public void RoundTrip_Stop() =>
        TimerEventKindExtensions.FromWire(TimerEventKind.Stop.ToWire()).Should().Be(TimerEventKind.Stop);
}
