using FluentAssertions;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.Projects;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.Projects.Exceptions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Application.Tests.Projects;

public sealed class ProjectTaskServiceExtensionsTests
{
    private readonly Mock<IProjectTaskRepository> _taskRepoMock = new();
    private readonly Mock<IProjectRepository> _projectRepoMock = new();
    private readonly Mock<IClientProjectsQuery> _queryMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private ProjectTaskService CreateSut() => new(
        _taskRepoMock.Object,
        _projectRepoMock.Object,
        _queryMock.Object,
        _clockMock.Object);

    private sealed class StaticClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly StaticClock Clock =
        new(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));

    private Project MakeProject(IReadOnlyList<string> teamMembers)
    {
        _clockMock.Setup(c => c.UtcNow).Returns(Clock.UtcNow);
        return Project.Create(
            _userId,
            Guid.NewGuid(),
            "P",
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            null,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            teamMembers,
            "violet",
            Clock);
    }

    private static ProjectTask MakeTask(Guid projectId, string name = "T") =>
        ProjectTask.Create(
            projectId, name, TaskType.Category, DomainTaskStatus.Open,
            true, null, null, null, Array.Empty<string>(), Clock);

    private void SetupTaskSave()
    {
        _taskRepoMock.Setup(r => r.AddAsync(It.IsAny<ProjectTask>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.NameExistsForProject(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
    }

    private void SetupProjectQuery(ProjectDto dto)
    {
        _queryMock.Setup(q => q.GetSingle(_userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);
    }

    private static ProjectDto MakeProjectDto(Guid projectId, params TaskDto[] tasks) => new()
    {
        Id = projectId,
        ClientId = Guid.NewGuid(),
        Name = "P",
        Description = "",
        Status = "active",
        Budget = new BudgetDto { Type = "time", Amount = 8 },
        HourlyRate = 0, LoggedHours = 0, LoggedAmount = 0, BillableHours = 0,
        StartDate = "2026-01-01", Deadline = "2026-12-31",
        TeamMembers = [],
        ColorAccent = "violet",
        Health = new HealthIndicatorsDto { BurnPercent = 0, IsOverBudget = false, DaysUntilDeadline = 365 },
        Tasks = tasks.ToList(),
    };

    // ── Create: assignee validation ──────────────────────────────────────────

    [Fact]
    public async Task Create_AssigneeInTeam_Succeeds()
    {
        var project = MakeProject(["Sarah", "Marcus"]);
        _projectRepoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        ProjectTask? captured = null;
        _taskRepoMock.Setup(r => r.AddAsync(It.IsAny<ProjectTask>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectTask, CancellationToken>((t, _) => captured = t)
            .Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.NameExistsForProject(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _queryMock.Setup(q => q.GetSingle(_userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult<ProjectDto?>(MakeProjectDto(project.Id,
                new TaskDto { Id = captured!.Id, ProjectId = project.Id, Name = "T", Type = "category", Status = "open", Billable = true, LoggedHours = 0, Assignee = "Sarah" })));

        var sut = CreateSut();
        var result = await sut.CreateAsync(_userId, project.Id, new CreateTaskRequest
        {
            Name = "T",
            Type = "category",
            Assignee = "Sarah",
        }, CancellationToken.None);

        result.Should().NotBeNull();
        result.Assignee.Should().Be("Sarah");
    }

    [Fact]
    public async Task Create_AssigneeNotInTeam_ThrowsAssigneeNotInTeamException()
    {
        var project = MakeProject(["Marcus"]);
        _projectRepoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        var sut = CreateSut();
        await sut.Invoking(s => s.CreateAsync(_userId, project.Id, new CreateTaskRequest
        {
            Name = "T",
            Type = "category",
            Assignee = "Sarah",
        }, CancellationToken.None))
        .Should().ThrowAsync<AssigneeNotInTeamException>();
    }

    [Fact]
    public async Task Create_DueDateBeforeProjectStart_ThrowsDomainException()
    {
        var project = MakeProject([]);
        _projectRepoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        var sut = CreateSut();
        // Project start = 2026-01-01; dueDate = 2025-12-31 is before
        await sut.Invoking(s => s.CreateAsync(_userId, project.Id, new CreateTaskRequest
        {
            Name = "T",
            Type = "category",
            DueDate = "2025-12-31",
        }, CancellationToken.None))
        .Should().ThrowAsync<TrackFlow.Domain.Common.DomainException>();
    }

    // ── Update: status free transitions (Q2) ────────────────────────────────

    [Fact]
    public async Task Update_StatusToDone_Succeeds()
    {
        var project = MakeProject([]);
        var task = MakeTask(project.Id);
        _taskRepoMock.Setup(r => r.GetByIdAsync(task.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);
        _projectRepoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.NameExistsForProject(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var taskDto = new TaskDto { Id = task.Id, ProjectId = project.Id, Name = "T", Type = "category", Status = "done", Billable = true, LoggedHours = 0 };
        SetupProjectQuery(MakeProjectDto(project.Id, taskDto));

        var sut = CreateSut();
        var result = await sut.UpdateAsync(_userId, task.Id, new UpdateTaskRequest { Status = "done" }, CancellationToken.None);
        result.Status.Should().Be("done");
    }

    [Fact]
    public async Task Update_StatusFromDoneBackToOpen_Succeeds()
    {
        var project = MakeProject([]);
        var task = ProjectTask.Create(project.Id, "T", TaskType.Category, DomainTaskStatus.Done, true, null, null, null, Array.Empty<string>(), Clock);
        _taskRepoMock.Setup(r => r.GetByIdAsync(task.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);
        _projectRepoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.NameExistsForProject(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var taskDto = new TaskDto { Id = task.Id, ProjectId = project.Id, Name = "T", Type = "category", Status = "open", Billable = true, LoggedHours = 0 };
        SetupProjectQuery(MakeProjectDto(project.Id, taskDto));

        var sut = CreateSut();
        // Q2: free transition back to open succeeds
        var result = await sut.UpdateAsync(_userId, task.Id, new UpdateTaskRequest { Status = "open" }, CancellationToken.None);
        result.Status.Should().Be("open");
    }

    [Fact]
    public async Task Update_AssigneeNotInTeam_ThrowsAssigneeNotInTeamException()
    {
        var project = MakeProject(["Marcus"]);
        var task = MakeTask(project.Id);
        _taskRepoMock.Setup(r => r.GetByIdAsync(task.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);
        _projectRepoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        var sut = CreateSut();
        await sut.Invoking(s => s.UpdateAsync(_userId, task.Id,
            new UpdateTaskRequest { Assignee = "Sarah" }, CancellationToken.None))
        .Should().ThrowAsync<AssigneeNotInTeamException>();
    }
}
