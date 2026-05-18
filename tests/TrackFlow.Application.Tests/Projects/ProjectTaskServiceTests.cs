using FluentAssertions;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.Projects;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

namespace TrackFlow.Application.Tests.Projects;

public sealed class ProjectTaskServiceTests
{
    private readonly Mock<IProjectTaskRepository> _taskRepoMock = new();
    private readonly Mock<IProjectRepository> _projectRepoMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private ProjectTaskService CreateSut() => new(
        _taskRepoMock.Object,
        _projectRepoMock.Object,
        _clockMock.Object);

    private IClock SetupClock()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(DateTimeOffset.UtcNow);
        return _clockMock.Object;
    }

    private sealed class StaticClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static Project MakeProject(Guid userId, string name = "P", string color = "violet", IClock? clock = null)
    {
        var fakeClock = clock ?? new StaticClock(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));
        return Project.Create(
            userId,
            Guid.NewGuid(),
            name,
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            null,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            [],
            color,
            fakeClock);
    }

    private static ProjectTask MakeTask(Guid projectId, string name, bool isBillable, IClock clock) =>
        ProjectTask.Create(projectId, name, TaskType.Category, DomainTaskStatus.Open, isBillable, null, null, null, Array.Empty<string>(), clock);

    [Fact]
    public async Task CreateAsync_HappyPath_ReturnsDto()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", clock);

        _projectRepoMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _taskRepoMock.Setup(r => r.AddAsync(It.IsAny<ProjectTask>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        var dto = await sut.CreateAsync(_userId, project.Id, new CreateTaskRequest("T1", true), CancellationToken.None);

        dto.Name.Should().Be("T1");
        dto.IsBillable.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_UnderForeignProject_ThrowsNotFoundException()
    {
        SetupClock();
        var foreignProjectId = Guid.NewGuid();
        _projectRepoMock.Setup(r => r.GetByIdAsync(foreignProjectId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync((Project?)null);

        var sut = CreateSut();
        await sut.Invoking(s => s.CreateAsync(_userId, foreignProjectId, new CreateTaskRequest("T", false), CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_Rename_ReturnsUpdatedDto()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", clock);
        var task = MakeTask(project.Id, "Old", false, clock);

        _taskRepoMock.Setup(r => r.GetByIdAsync(task.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        var dto = await sut.UpdateAsync(_userId, task.Id, new UpdateTaskRequest("New", null), CancellationToken.None);

        dto.Name.Should().Be("New");
    }

    [Fact]
    public async Task UpdateAsync_ToggleBillable_UpdatesFlag()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", clock);
        var task = MakeTask(project.Id, "T", false, clock);

        _taskRepoMock.Setup(r => r.GetByIdAsync(task.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        var dto = await sut.UpdateAsync(_userId, task.Id, new UpdateTaskRequest(null, true), CancellationToken.None);

        dto.IsBillable.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteAsync_SetsIsDeleted()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", clock);
        var task = MakeTask(project.Id, "T", false, clock);

        _taskRepoMock.Setup(r => r.GetByIdAsync(task.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _taskRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.SoftDeleteAsync(_userId, task.Id, CancellationToken.None);

        task.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteAsync_CrossUser_ThrowsNotFoundException()
    {
        SetupClock();
        var foreignTaskId = Guid.NewGuid();
        _taskRepoMock.Setup(r => r.GetByIdAsync(foreignTaskId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync((ProjectTask?)null);

        var sut = CreateSut();
        await sut.Invoking(s => s.SoftDeleteAsync(_userId, foreignTaskId, CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }
}
