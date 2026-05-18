using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class ProjectExtensionTests
{
    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FakeClock(Now);
    private static readonly FakeClock LaterClock = new FakeClock(Now.AddHours(1));

    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly Deadline = new(2026, 12, 31);

    private static Project MakeProject(
        string name = "Alpha",
        DateOnly? start = null,
        DateOnly? deadline = null,
        Budget? budget = null,
        Money? rate = null,
        IEnumerable<string>? teamMembers = null,
        string colorAccent = "violet") =>
        Project.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            name,
            "",
            ProjectStatus.Active,
            budget ?? Budget.Hours(8),
            rate,
            start ?? Start,
            deadline ?? Deadline,
            teamMembers ?? [],
            colorAccent,
            Clock);

    private static ProjectTask MakeTask(Guid projectId, string? assignee, IReadOnlyList<string> team) =>
        ProjectTask.Create(projectId, "Task", TaskType.Category, DomainTaskStatus.Open,
            true, assignee, null, null, team, Clock);

    [Fact]
    public void Create_ThrowsWhenDeadlineBeforeStartDate() =>
        FluentActions.Invoking(() => MakeProject(start: new DateOnly(2026, 12, 31), deadline: new DateOnly(2026, 1, 1)))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_AcceptsDeadlineEqualsStartDate() =>
        FluentActions.Invoking(() => MakeProject(start: new DateOnly(2026, 6, 1), deadline: new DateOnly(2026, 6, 1)))
            .Should().NotThrow();

    [Fact]
    public void Create_ThrowsWhenBudgetAmountIsZero() =>
        FluentActions.Invoking(() => MakeProject(budget: Budget.Hours(0)))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsWhenHourlyRateIsNegative() =>
        FluentActions.Invoking(() => MakeProject(rate: new Money(-1m, "USD")))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_AcceptsZeroHourlyRate() =>
        FluentActions.Invoking(() => MakeProject(rate: new Money(0m, "USD")))
            .Should().NotThrow();

    [Fact]
    public void Create_ThrowsOnDuplicateTeamMembers() =>
        FluentActions.Invoking(() => MakeProject(teamMembers: ["Alice", "Alice"]))
            .Should().Throw<DomainException>();

    [Fact]
    public void Create_ThrowsOnBlankTeamMember() =>
        FluentActions.Invoking(() => MakeProject(teamMembers: ["  "]))
            .Should().Throw<DomainException>();

    [Fact]
    public void Reschedule_UpdatesDates()
    {
        var project = MakeProject();
        var newStart = new DateOnly(2026, 3, 1);
        var newDeadline = new DateOnly(2026, 9, 30);
        project.Reschedule(newStart, newDeadline, LaterClock);

        project.StartDate.Should().Be(newStart);
        project.Deadline.Should().Be(newDeadline);
        project.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void Reschedule_ThrowsWhenNewDeadlineBeforeNewStartDate()
    {
        var project = MakeProject();
        FluentActions.Invoking(() => project.Reschedule(new DateOnly(2026, 9, 1), new DateOnly(2026, 1, 1), LaterClock))
            .Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(ProjectStatus.Active)]
    [InlineData(ProjectStatus.OnHold)]
    [InlineData(ProjectStatus.Completed)]
    [InlineData(ProjectStatus.Archived)]
    public void SetStatus_AcceptsAllValues(ProjectStatus status)
    {
        var project = MakeProject();
        project.SetStatus(status, LaterClock);
        project.Status.Should().Be(status);
    }

    [Fact]
    public void ChangeBudget_ReplacesVO()
    {
        var project = MakeProject(budget: Budget.Hours(10));
        var newBudget = Budget.Money(5000);
        project.ChangeBudget(newBudget, LaterClock);

        project.Budget.Type.Should().Be(BudgetType.Money);
        project.Budget.Amount.Should().Be(5000m);
        project.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void SetTeamMembers_ReturnsIdsOfTasksWithRemovedAssignees()
    {
        var team = new List<string> { "Sarah", "Marcus" };
        var project = MakeProject(teamMembers: team);

        var sarahTask = MakeTask(project.Id, "Sarah", team.AsReadOnly());
        var marcusTask = MakeTask(project.Id, "Marcus", team.AsReadOnly());
        var unassignedTask = MakeTask(project.Id, null, team.AsReadOnly());

        var reconciledIds = project.SetTeamMembers(["Marcus"], [sarahTask, marcusTask, unassignedTask], LaterClock);

        reconciledIds.Should().ContainSingle().Which.Should().Be(sarahTask.Id);
        sarahTask.Assignee.Should().BeNull();
        marcusTask.Assignee.Should().Be("Marcus");
    }

    [Fact]
    public void Recolor_UpdatesColorAccent()
    {
        var project = MakeProject(colorAccent: "violet");
        project.Recolor("emerald", LaterClock);
        project.ColorAccent.Should().Be("emerald");
        project.Timestamps.UpdatedAt.Should().Be(LaterClock.UtcNow);
    }

    [Fact]
    public void Recolor_ThrowsOnOffPaletteColor()
    {
        var project = MakeProject();
        FluentActions.Invoking(() => project.Recolor("pink", LaterClock))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void AddTeamMember_AddsNewMember()
    {
        var project = MakeProject(teamMembers: ["Alice"]);
        project.AddTeamMember("Bob", LaterClock);
        project.TeamMembers.Should().Contain("Bob");
    }

    [Fact]
    public void AddTeamMember_ThrowsOnDuplicate()
    {
        var project = MakeProject(teamMembers: ["Alice"]);
        FluentActions.Invoking(() => project.AddTeamMember("Alice", LaterClock))
            .Should().Throw<DomainException>();
    }
}
