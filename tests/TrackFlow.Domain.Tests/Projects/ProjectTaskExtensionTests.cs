using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class ProjectTaskExtensionTests
{
    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FakeClock(Now);
    private static readonly FakeClock LaterClock = new FakeClock(Now.AddHours(1));
    private static readonly Guid ProjectId = Guid.NewGuid();

    private static ProjectTask MakeTask(
        DomainTaskStatus status = DomainTaskStatus.Open,
        string? assignee = null,
        IReadOnlyList<string>? team = null) =>
        ProjectTask.Create(ProjectId, "My Task", TaskType.Category, status,
            true, assignee, null, null, team ?? Array.Empty<string>(), Clock);

    [Theory]
    [InlineData(DomainTaskStatus.Open, DomainTaskStatus.InProgress)]
    [InlineData(DomainTaskStatus.InProgress, DomainTaskStatus.Open)]
    [InlineData(DomainTaskStatus.Open, DomainTaskStatus.Done)]
    [InlineData(DomainTaskStatus.Done, DomainTaskStatus.Open)]
    [InlineData(DomainTaskStatus.InProgress, DomainTaskStatus.Done)]
    [InlineData(DomainTaskStatus.Done, DomainTaskStatus.InProgress)]
    public void SetStatus_AcceptsAllDirectedPairs(DomainTaskStatus from, DomainTaskStatus to)
    {
        var task = MakeTask(status: from);
        task.SetStatus(to, LaterClock);
        task.Status.Should().Be(to);
    }

    [Fact]
    public void Assign_Null_AlwaysSucceeds()
    {
        var task = MakeTask(assignee: null);
        FluentActions.Invoking(() => task.Assign(null, ["Alice", "Bob"], LaterClock))
            .Should().NotThrow();
        task.Assignee.Should().BeNull();
    }

    [Fact]
    public void Assign_ThrowsWhenAssigneeNotInTeam()
    {
        var task = MakeTask();
        FluentActions.Invoking(() => task.Assign("Sarah", ["Marcus"], LaterClock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void Assign_SucceedsWhenAssigneeIsInTeam()
    {
        var task = MakeTask(team: ["Sarah", "Marcus"]);
        FluentActions.Invoking(() => task.Assign("Sarah", ["Sarah", "Marcus"], LaterClock))
            .Should().NotThrow();
        task.Assignee.Should().Be("Sarah");
    }

    [Fact]
    public void Assign_IsCaseSensitive()
    {
        var task = MakeTask();
        FluentActions.Invoking(() => task.Assign("sarah", ["Sarah"], LaterClock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void SetEstimate_ThrowsOnNegativeValue()
    {
        var task = MakeTask();
        FluentActions.Invoking(() => task.SetEstimate(-1m, LaterClock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void SetEstimate_AcceptsNull()
    {
        var task = MakeTask();
        FluentActions.Invoking(() => task.SetEstimate(null, LaterClock))
            .Should().NotThrow();
        task.EstimatedHours.Should().BeNull();
    }

    [Fact]
    public void SetEstimate_AcceptsZero()
    {
        var task = MakeTask();
        FluentActions.Invoking(() => task.SetEstimate(0m, LaterClock))
            .Should().NotThrow();
        task.EstimatedHours.Should().Be(0m);
    }

    [Fact]
    public void SetEstimate_UpdatesValue()
    {
        var task = MakeTask();
        task.SetEstimate(8m, LaterClock);
        task.EstimatedHours.Should().Be(8m);
        task.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void SetDueDate_UpdatesValue()
    {
        var task = MakeTask();
        var dueDate = new DateOnly(2026, 6, 30);
        task.SetDueDate(dueDate, LaterClock);
        task.DueDate.Should().Be(dueDate);
    }

    [Fact]
    public void SetType_UpdatesValue()
    {
        var task = MakeTask();
        task.SetType(TaskType.Deliverable, LaterClock);
        task.Type.Should().Be(TaskType.Deliverable);
        task.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }
}
