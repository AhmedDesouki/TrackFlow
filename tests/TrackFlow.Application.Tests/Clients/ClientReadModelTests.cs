using FluentAssertions;
using Moq;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Tests.Clients;

public sealed class ClientReadModelTests
{
    private readonly Mock<IClientListItemsQuery> _listQueryMock = new();
    private readonly Mock<IClientWithStatsQuery> _statsQueryMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private ClientReadModel CreateSut() => new(_listQueryMock.Object, _statsQueryMock.Object);

    [Fact]
    public async Task List_DelegatesToListQuery()
    {
        var expected = new List<ClientListItemDto>
        {
            new() { Id = Guid.NewGuid(), Name = "Acme", Industry = "Tech",
                    AvatarColor = "violet", ActiveProjectCount = 1, TotalProjectCount = 2 }
        };
        _listQueryMock.Setup(q => q.Run(_userId, "ac", default)).ReturnsAsync(expected);

        var sut = CreateSut();
        var result = await sut.List(_userId, "ac", default);

        result.Should().BeEquivalentTo(expected);
        _listQueryMock.Verify(q => q.Run(_userId, "ac", default), Times.Once);
    }

    [Fact]
    public async Task GetWithStats_DelegatesToStatsQuery()
    {
        var clientId = Guid.NewGuid();
        var expected = new ClientWithStatsDto
        {
            Id = clientId,
            Name = "Acme",
            Industry = "Tech",
            Email = "a@b.com",
            Notes = "",
            AvatarColor = "violet",
            CreatedAt = DateTimeOffset.UtcNow,
            Stats = new ClientStatsDto
            {
                ProjectCountByStatus = new ProjectCountByStatusDto
                    { Active = 0, OnHold = 0, Completed = 0, Archived = 0 },
                TotalHours = 0,
                TotalAmount = 0
            }
        };
        _statsQueryMock.Setup(q => q.Run(_userId, clientId, default)).ReturnsAsync(expected);

        var sut = CreateSut();
        var result = await sut.GetWithStats(_userId, clientId, default);

        result.Should().BeEquivalentTo(expected);
        _statsQueryMock.Verify(q => q.Run(_userId, clientId, default), Times.Once);
    }

    [Fact]
    public async Task GetWithStats_WhenNotFound_ReturnsNull()
    {
        var clientId = Guid.NewGuid();
        _statsQueryMock.Setup(q => q.Run(_userId, clientId, default))
            .ReturnsAsync((ClientWithStatsDto?)null);

        var sut = CreateSut();
        var result = await sut.GetWithStats(_userId, clientId, default);

        result.Should().BeNull();
    }
}
