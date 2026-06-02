using FluentAssertions;
using Moq;
using TrackFlow.Application.Projects;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Application.Tests.Projects;

public sealed class ProjectPickerProjectionTests
{
    private readonly Mock<IProjectRepository> _repoMock = new();
    private readonly Mock<IActiveTimerRepository> _timerMock = new();
    private readonly Mock<IProjectReader> _readerMock = new();
    private readonly Mock<IClientRepository> _clientsMock = new();
    private readonly Mock<IColorAccentAllocator> _colorMock = new();
    private readonly Mock<IClientProjectsQuery> _queryMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private ProjectService CreateSut() => new(
        _repoMock.Object,
        _timerMock.Object,
        _readerMock.Object,
        _clientsMock.Object,
        _colorMock.Object,
        _queryMock.Object,
        _clockMock.Object);

    [Fact]
    public async Task ListAsync_Default_PassesIncludeInactiveFalseToReader()
    {
        var expected = (IReadOnlyList<ProjectOptionDto>)[];
        _readerMock.Setup(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>(), false))
            .ReturnsAsync(expected);

        var sut = CreateSut();
        var result = await sut.ListAsync(_userId, CancellationToken.None);

        result.Should().BeSameAs(expected);
        _readerMock.Verify(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>(), false), Times.Once);
    }

    [Fact]
    public async Task ListAsync_WithIncludeInactive_PassesTrueToReader()
    {
        var allProjects = (IReadOnlyList<ProjectOptionDto>)
        [
            new ProjectOptionDto(Guid.NewGuid(), "Active", "ClientA", "violet", null, []),
            new ProjectOptionDto(Guid.NewGuid(), "Archived", "ClientA", "amber", null, []),
        ];
        _readerMock.Setup(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>(), true))
            .ReturnsAsync(allProjects);

        var sut = CreateSut();
        var result = await sut.ListAsync(_userId, CancellationToken.None, includeInactive: true);

        result.Should().HaveCount(2);
        _readerMock.Verify(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>(), true), Times.Once);
    }

    [Fact]
    public async Task ListAsync_ClientFieldPopulated_WhenReaderReturnsClientName()
    {
        var clientName = "AcmeCorp";
        var projects = (IReadOnlyList<ProjectOptionDto>)
        [
            new ProjectOptionDto(Guid.NewGuid(), "Alpha", clientName, "sky", 150m, []),
        ];
        _readerMock.Setup(r => r.ListByUserAsync(_userId, It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync(projects);

        var sut = CreateSut();
        var result = await sut.ListAsync(_userId, CancellationToken.None);

        result[0].Client.Should().Be(clientName);
    }
}
