using FluentAssertions;
using Moq;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Clients.DTOs;
using TrackFlow.Application.Clients.Exceptions;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Tests.Clients;

public sealed class ClientServiceTests
{
    private readonly Mock<IClientRepository> _repoMock = new();
    private readonly Mock<IClientWithStatsQuery> _statsQueryMock = new();
    private readonly Mock<IClientListItemsQuery> _listQueryMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private ClientService CreateSut() => new(
        _repoMock.Object,
        _statsQueryMock.Object,
        _listQueryMock.Object,
        _clockMock.Object);

    private void SetupClock() =>
        _clockMock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static ClientWithStatsDto MakeStatsDto(Guid id) => new()
    {
        Id = id,
        Name = "Acme",
        Industry = "Tech",
        Email = "a@b.com",
        Notes = "",
        AvatarColor = "violet",
        CreatedAt = DateTimeOffset.UtcNow,
        Stats = new ClientStatsDto
        {
            ProjectCountByStatus = new ProjectCountByStatusDto
            {
                Active = 0, OnHold = 0, Completed = 0, Archived = 0
            },
            TotalHours = 0,
            TotalAmount = 0
        }
    };

    [Fact]
    public async Task Create_HappyPath_ReturnsDto()
    {
        SetupClock();
        var req = new CreateClientRequest
        {
            Name = "Acme", Industry = "Tech", Email = "a@b.com", AvatarColor = "violet"
        };
        _repoMock.Setup(r => r.NameExistsForUser(_userId, "Acme", null, default)).ReturnsAsync(false);
        _repoMock.Setup(r => r.Add(It.IsAny<Domain.Clients.Client>(), default)).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChanges(default)).Returns(Task.CompletedTask);
        var expectedId = Guid.NewGuid();
        _statsQueryMock
            .Setup(q => q.Run(_userId, It.IsAny<Guid>(), default))
            .ReturnsAsync(MakeStatsDto(expectedId));

        var sut = CreateSut();
        var result = await sut.Create(_userId, req, default);

        result.Should().NotBeNull();
        result.Name.Should().Be("Acme");
    }

    [Fact]
    public async Task Create_CollidingName_ThrowsDuplicateClientNameException()
    {
        SetupClock();
        var req = new CreateClientRequest
        {
            Name = "Dupe", Industry = "Tech", Email = "a@b.com", AvatarColor = "violet"
        };
        _repoMock.Setup(r => r.NameExistsForUser(_userId, "Dupe", null, default)).ReturnsAsync(true);

        var sut = CreateSut();
        await sut.Invoking(s => s.Create(_userId, req, default))
            .Should().ThrowAsync<DuplicateClientNameException>();
    }

    [Fact]
    public async Task Create_NoAvatarColor_AutoAssignsFromPalette()
    {
        SetupClock();
        var req = new CreateClientRequest
        {
            Name = "NewClient", Industry = "Design", Email = "x@y.com"
        };
        _repoMock.Setup(r => r.NameExistsForUser(_userId, "NewClient", null, default)).ReturnsAsync(false);
        _listQueryMock.Setup(q => q.Run(_userId, null, default))
            .ReturnsAsync(new List<ClientListItemDto>
            {
                new() { Id = Guid.NewGuid(), Name = "A", Industry = "X", AvatarColor = "violet",
                         ActiveProjectCount = 0, TotalProjectCount = 0 }
            });
        _repoMock.Setup(r => r.Add(It.IsAny<Domain.Clients.Client>(), default)).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChanges(default)).Returns(Task.CompletedTask);
        _statsQueryMock
            .Setup(q => q.Run(_userId, It.IsAny<Guid>(), default))
            .ReturnsAsync(MakeStatsDto(Guid.NewGuid()) with { AvatarColor = "amber" });

        var sut = CreateSut();
        var result = await sut.Create(_userId, req, default);

        result.AvatarColor.Should().Be("amber");
    }

    [Fact]
    public async Task Update_NoNameChange_SkipsUniquenessCheck()
    {
        SetupClock();
        var clientId = Guid.NewGuid();
        var client = MakeClient(clientId);
        _repoMock.Setup(r => r.GetById(clientId, _userId, default)).ReturnsAsync(client);
        _repoMock.Setup(r => r.SaveChanges(default)).Returns(Task.CompletedTask);
        var dto = MakeStatsDto(clientId);
        _statsQueryMock.Setup(q => q.Run(_userId, clientId, default)).ReturnsAsync(dto);

        var req = new UpdateClientRequest { Email = "new@email.com" };
        var sut = CreateSut();
        await sut.Update(_userId, clientId, req, default);

        _repoMock.Verify(r => r.NameExistsForUser(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Update_RenameToCollidingName_Throws()
    {
        SetupClock();
        var clientId = Guid.NewGuid();
        var client = MakeClient(clientId);
        _repoMock.Setup(r => r.GetById(clientId, _userId, default)).ReturnsAsync(client);
        _repoMock.Setup(r => r.NameExistsForUser(_userId, "Taken", clientId, default)).ReturnsAsync(true);

        var req = new UpdateClientRequest { Name = "Taken" };
        var sut = CreateSut();
        await sut.Invoking(s => s.Update(_userId, clientId, req, default))
            .Should().ThrowAsync<DuplicateClientNameException>();
    }

    private Domain.Clients.Client MakeClient(Guid id)
    {
        var clock = _clockMock.Object;
        var client = Domain.Clients.Client.Create(
            _userId, "Original", "Tech", "orig@test.com",
            null, null, null, "violet", clock);
        return client;
    }
}
