using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.TimeTracking;

public sealed class ActiveTimerTests
{
    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; }
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
    }

    private static readonly DateTimeOffset Base = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Start_HappyPath_SetsAllProperties()
    {
        var clock = new FakeClock(Base);
        var timer = ActiveTimer.Start(UserId, null, null, "Meeting", false, null, clock);

        timer.Id.Should().NotBeEmpty();
        timer.UserId.Should().Be(UserId);
        timer.StartedAt.Should().Be(Base);
        timer.IsActive.Should().BeTrue();
        timer.IsBillable.Should().BeFalse();
    }

    [Fact]
    public void Start_BillableWithoutRate_Throws()
    {
        var clock = new FakeClock(Base);
        var act = () => ActiveTimer.Start(UserId, null, null, "", true, null, clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateAssignment_PreservesStartedAt()
    {
        var clock = new FakeClock(Base);
        var timer = ActiveTimer.Start(UserId, null, null, "Meeting", false, null, clock);

        clock.UtcNow = Base.AddHours(1);
        timer.UpdateAssignment("Updated", null, null, false, null, clock);

        timer.StartedAt.Should().Be(Base);
        timer.Description.Should().Be("Updated");
    }

    [Fact]
    public void DetachProject_SetsProjectAndTaskToNull()
    {
        var projectId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var clock = new FakeClock(Base);
        var timer = ActiveTimer.Start(UserId, projectId, taskId, "Dev", false, null, clock);

        timer.DetachProject(clock);

        timer.ProjectId.Should().BeNull();
        timer.ProjectTaskId.Should().BeNull();
    }

    [Fact]
    public void Stop_WithElapsedTime_ReturnsTimeEntry()
    {
        var clock = new FakeClock(Base);
        var timer = ActiveTimer.Start(UserId, null, null, "Work", false, null, clock);

        clock.UtcNow = Base.AddHours(1);
        var entry = timer.Stop(clock);

        entry.Should().NotBeNull();
        entry.Range.StartedAt.Should().Be(Base);
        entry.Range.EndedAt.Should().Be(Base.AddHours(1));
    }

    [Fact]
    public void Stop_WithZeroElapsed_ThrowsZeroElapsedDomainException()
    {
        var clock = new FakeClock(Base);
        var timer = ActiveTimer.Start(UserId, null, null, "Work", false, null, clock);

        var act = () => timer.Stop(clock);
        act.Should().Throw<ZeroElapsedDomainException>();
    }

    [Fact]
    public void Stop_WithNegativeElapsed_ThrowsZeroElapsedDomainException()
    {
        var clock = new FakeClock(Base);
        var timer = ActiveTimer.Start(UserId, null, null, "Work", false, null, clock);

        clock.UtcNow = Base.AddSeconds(-10);
        var act = () => timer.Stop(clock);
        act.Should().Throw<ZeroElapsedDomainException>();
    }
}
