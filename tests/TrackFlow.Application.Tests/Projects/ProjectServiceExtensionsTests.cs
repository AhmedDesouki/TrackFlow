using FluentAssertions;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.Projects;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.Projects.Exceptions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Clients;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Tests.Projects;

public sealed class ProjectServiceExtensionsTests
{
    private readonly Mock<IProjectRepository> _repoMock = new();
    private readonly Mock<IActiveTimerRepository> _timerMock = new();
    private readonly Mock<IProjectReader> _readerMock = new();
    private readonly Mock<IClientRepository> _clientsMock = new();
    private readonly Mock<IColorAccentAllocator> _colorMock = new();
    private readonly Mock<IClientProjectsQuery> _queryMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();

    private ProjectService CreateSut() => new(
        _repoMock.Object,
        _timerMock.Object,
        _readerMock.Object,
        _clientsMock.Object,
        _colorMock.Object,
        _queryMock.Object,
        _clockMock.Object);

    private void SetupClock() =>
        _clockMock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));

    private Client MakeClient() => Client.Create(
        _userId,
        "TestClient",
        "Technology",
        "test@example.com",
        null, null, null,
        "violet",
        _clockMock.Object);

    private static Project MakeProject(Guid userId, Guid clientId, string name = "P", string color = "violet", ProjectStatus status = ProjectStatus.Active)
    {
        var fakeClock = new StaticClock(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));
        return Project.Create(
            userId,
            clientId,
            name,
            "",
            status,
            Budget.Hours(8),
            null,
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
    public async Task Create_CallsAllocatorWithActiveClientColors()
    {
        SetupClock();
        var client = MakeClient();
        var activeProject = MakeProject(_userId, _clientId, "Existing", "violet", ProjectStatus.Active);

        _clientsMock.Setup(r => r.GetById(_clientId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);
        _repoMock.Setup(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Project>)[activeProject]);
        _repoMock.Setup(r => r.NameExistsForClient(_clientId, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _colorMock.Setup(a => a.Allocate(It.IsAny<IReadOnlyList<string>>())).Returns("amber");
        _queryMock.Setup(q => q.GetSingle(_userId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectDto
            {
                Id = Guid.NewGuid(), ClientId = _clientId, Name = "NewProj",
                Description = "", Status = "active",
                Budget = new BudgetDto { Type = "time", Amount = 8 },
                HourlyRate = 0, LoggedHours = 0, LoggedAmount = 0, BillableHours = 0,
                StartDate = "2026-01-01", Deadline = "2026-12-31",
                TeamMembers = [], Tasks = [],
                Health = new HealthIndicatorsDto { BurnPercent = 0, IsOverBudget = false, DaysUntilDeadline = 365 },
                ColorAccent = "amber",
            });

        var req = new CreateProjectRequest
        {
            Name = "NewProj",
            Budget = new BudgetDto { Type = "time", Amount = 8 },
            HourlyRate = 0,
            StartDate = "2026-01-01",
            Deadline = "2026-12-31",
        };

        var sut = CreateSut();
        await sut.Create(_userId, _clientId, req, CancellationToken.None);

        _colorMock.Verify(a => a.Allocate(
            It.Is<IReadOnlyList<string>>(colors => colors.Count == 1 && colors[0] == "violet")),
            Times.Once);
    }

    [Fact]
    public async Task Create_ThrowsDuplicateProjectNameException_WhenNameExists()
    {
        SetupClock();
        var client = MakeClient();

        _clientsMock.Setup(r => r.GetById(_clientId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);
        _repoMock.Setup(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Project>)[]);
        _colorMock.Setup(a => a.Allocate(It.IsAny<IReadOnlyList<string>>())).Returns("violet");
        _repoMock.Setup(r => r.NameExistsForClient(_clientId, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var req = new CreateProjectRequest
        {
            Name = "DupName",
            Budget = new BudgetDto { Type = "time", Amount = 8 },
            HourlyRate = 0,
            StartDate = "2026-01-01",
            Deadline = "2026-12-31",
        };

        var sut = CreateSut();
        await sut.Invoking(s => s.Create(_userId, _clientId, req, CancellationToken.None))
            .Should().ThrowAsync<DuplicateProjectNameException>();
    }

    [Fact]
    public async Task Create_ThrowsNotFoundException_WhenClientNotOwned()
    {
        SetupClock();
        _clientsMock.Setup(r => r.GetById(_clientId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        var req = new CreateProjectRequest
        {
            Name = "P",
            Budget = new BudgetDto { Type = "time", Amount = 8 },
            HourlyRate = 0,
            StartDate = "2026-01-01",
            Deadline = "2026-12-31",
        };

        var sut = CreateSut();
        await sut.Invoking(s => s.Create(_userId, _clientId, req, CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Update_ThrowsDomainException_WhenStartDateChangedWithTimeEntries()
    {
        SetupClock();
        var project = MakeProject(_userId, _clientId, "P");

        _repoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        _repoMock.Setup(r => r.HasAnyTimeEntries(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var req = new UpdateProjectRequest { StartDate = "2026-02-01" };

        var sut = CreateSut();
        await sut.Invoking(s => s.Update(_userId, project.Id, req, CancellationToken.None))
            .Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Update_ColorAccent_IsAccepted()
    {
        SetupClock();
        var project = MakeProject(_userId, _clientId, "P", "violet");

        _repoMock.Setup(r => r.GetByIdWithTasks(project.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var updatedDto = new ProjectDto
        {
            Id = project.Id, ClientId = _clientId, Name = "P",
            Description = "", Status = "active",
            Budget = new BudgetDto { Type = "time", Amount = 8 },
            HourlyRate = 0, LoggedHours = 0, LoggedAmount = 0, BillableHours = 0,
            StartDate = "2026-01-01", Deadline = "2026-12-31",
            TeamMembers = [], Tasks = [],
            Health = new HealthIndicatorsDto { BurnPercent = 0, IsOverBudget = false, DaysUntilDeadline = 365 },
            ColorAccent = "sky",
        };
        _queryMock.Setup(q => q.GetSingle(_userId, project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedDto);

        var req = new UpdateProjectRequest { ColorAccent = "sky" };

        var sut = CreateSut();
        var result = await sut.Update(_userId, project.Id, req, CancellationToken.None);

        result.ColorAccent.Should().Be("sky");
    }
}
