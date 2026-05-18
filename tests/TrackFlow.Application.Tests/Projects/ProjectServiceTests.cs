using FluentAssertions;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.Projects;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Tests.Projects;

public sealed class ProjectServiceTests
{
    private readonly Mock<IProjectRepository> _repoMock = new();
    private readonly Mock<IActiveTimerRepository> _timerMock = new();
    private readonly Mock<IProjectReader> _readerMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private ProjectService CreateSut() => new(
        _repoMock.Object,
        _timerMock.Object,
        _readerMock.Object,
        _clockMock.Object);

    private IClock SetupClock()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(DateTimeOffset.UtcNow);
        return _clockMock.Object;
    }

    private static Project MakeProject(Guid userId, string name = "P", string color = "violet", Money? rate = null, IClock? clock = null)
    {
        var fakeClock = clock ?? new StaticClock(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));
        return Project.Create(
            userId,
            Guid.NewGuid(),
            name,
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            rate,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            [],
            color,
            fakeClock);
    }

    private sealed class StaticClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    [Fact]
    public async Task CreateAsync_HappyPath_ReturnsDto()
    {
        SetupClock();
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _timerMock.Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((ActiveTimer?)null);

        var sut = CreateSut();
        var request = new CreateProjectRequest("My Project", "violet", null);
        var dto = await sut.CreateAsync(_userId, request, CancellationToken.None);

        dto.Should().NotBeNull();
        dto.Name.Should().Be("My Project");
        dto.Color.Should().Be("violet");
        dto.Client.Should().BeNull();
        dto.Tasks.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_WithRate_SetsDefaultRate()
    {
        SetupClock();
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        var dto = await sut.CreateAsync(_userId, new CreateProjectRequest("P", "amber", 100m), CancellationToken.None);

        dto.DefaultRate.Should().Be(100m);
    }

    [Fact]
    public async Task UpdateAsync_Rename_ReturnsUpdatedDto()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "Old", "violet", null, clock);
        _repoMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var expected = new ProjectOptionDto(project.Id, "New", null, "violet", null, []);
        _readerMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var sut = CreateSut();
        var dto = await sut.UpdateAsync(_userId, project.Id, new UpdateProjectRequest("New", null, null), CancellationToken.None);

        dto.Name.Should().Be("New");
    }

    [Fact]
    public async Task UpdateAsync_CrossUser_ThrowsNotFoundException()
    {
        SetupClock();
        var foreignId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(foreignId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync((Project?)null);

        var sut = CreateSut();
        await sut.Invoking(s => s.UpdateAsync(_userId, foreignId, new UpdateProjectRequest("x", null, null), CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task SoftDeleteAsync_DetachesActiveTimerWhenProjectMatches()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", null, clock);
        var timer = ActiveTimer.Start(_userId, project.Id, null, "work", false, null, clock);

        _repoMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _timerMock.Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(timer);

        var sut = CreateSut();
        await sut.SoftDeleteAsync(_userId, project.Id, CancellationToken.None);

        timer.ProjectId.Should().BeNull();
        project.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteAsync_NoActiveTimer_CompletesWithoutError()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", null, clock);

        _repoMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _timerMock.Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((ActiveTimer?)null);

        var sut = CreateSut();
        await sut.Invoking(s => s.SoftDeleteAsync(_userId, project.Id, CancellationToken.None))
            .Should().NotThrowAsync();
    }

    [Fact]
    public async Task SoftDeleteAsync_CrossUser_ThrowsNotFoundException()
    {
        SetupClock();
        var foreignId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(foreignId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync((Project?)null);

        var sut = CreateSut();
        await sut.Invoking(s => s.SoftDeleteAsync(_userId, foreignId, CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ListAsync_DelegatesToReader()
    {
        var expected = (IReadOnlyList<ProjectOptionDto>)[new ProjectOptionDto(Guid.NewGuid(), "P", null, "sky", null, [])];
        _readerMock.Setup(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var sut = CreateSut();
        var result = await sut.ListAsync(_userId, CancellationToken.None);

        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task UpdateAsync_SetColor_UpdatesColor()
    {
        var clock = SetupClock();
        var project = MakeProject(_userId, "P", "violet", null, clock);
        _repoMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var expected = new ProjectOptionDto(project.Id, "P", null, "rose", null, []);
        _readerMock.Setup(r => r.GetByIdAsync(project.Id, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var sut = CreateSut();
        var dto = await sut.UpdateAsync(_userId, project.Id, new UpdateProjectRequest(null, "rose", null), CancellationToken.None);

        dto.Color.Should().Be("rose");
    }
}
