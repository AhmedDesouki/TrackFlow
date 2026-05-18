using FluentAssertions;
using Moq;
using TrackFlow.Application.Preferences;
using TrackFlow.Application.Preferences.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Clients;
using TrackFlow.Domain.Preferences;

namespace TrackFlow.Application.Tests.Preferences;

public sealed class UserPreferencesServiceTests
{
    private readonly Mock<IUserPreferencesRepository> _repoMock = new();
    private readonly Mock<IClientRepository> _clientsMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private UserPreferencesService CreateSut() => new(
        _repoMock.Object,
        _clientsMock.Object,
        _clockMock.Object);

    private void SetupClock() =>
        _clockMock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task GetForUser_NoRowExists_ReturnsEmptyDto()
    {
        _repoMock.Setup(r => r.GetByUserId(_userId, default)).ReturnsAsync((UserPreferences?)null);

        var sut = CreateSut();
        var result = await sut.GetForUser(_userId, default);

        result.LastSelectedClientId.Should().BeNull();
    }

    [Fact]
    public async Task GetForUser_WithSoftDeletedClient_ReturnsNullClientId()
    {
        SetupClock();
        var prefs = UserPreferences.ForUser(_userId, _clockMock.Object);
        var clientId = Guid.NewGuid();
        prefs.SetLastSelectedClient(clientId, _clockMock.Object);
        _repoMock.Setup(r => r.GetByUserId(_userId, default)).ReturnsAsync(prefs);
        _clientsMock.Setup(c => c.GetById(clientId, _userId, default)).ReturnsAsync((Client?)null);

        var sut = CreateSut();
        var result = await sut.GetForUser(_userId, default);

        result.LastSelectedClientId.Should().BeNull();
    }

    [Fact]
    public async Task Update_ValidClientId_AddsRowAndSaves()
    {
        SetupClock();
        var clientId = Guid.NewGuid();
        var client = MakeClient(clientId);
        _clientsMock.Setup(c => c.GetById(clientId, _userId, default)).ReturnsAsync(client);
        _repoMock.Setup(r => r.GetByUserId(_userId, default)).ReturnsAsync((UserPreferences?)null);
        _repoMock.Setup(r => r.Add(It.IsAny<UserPreferences>(), default)).Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChanges(default)).Returns(Task.CompletedTask);

        var req = new UpdateUserPreferencesRequest { LastSelectedClientId = clientId };
        var sut = CreateSut();
        var result = await sut.Update(_userId, req, default);

        result.LastSelectedClientId.Should().Be(clientId);
        _repoMock.Verify(r => r.Add(It.IsAny<UserPreferences>(), default), Times.Once);
        _repoMock.Verify(r => r.SaveChanges(default), Times.Once);
    }

    [Fact]
    public async Task Update_ExistingRow_SavesWithoutAdd()
    {
        SetupClock();
        var prefs = UserPreferences.ForUser(_userId, _clockMock.Object);
        var clientId = Guid.NewGuid();
        var client = MakeClient(clientId);
        _clientsMock.Setup(c => c.GetById(clientId, _userId, default)).ReturnsAsync(client);
        _repoMock.Setup(r => r.GetByUserId(_userId, default)).ReturnsAsync(prefs);
        _repoMock.Setup(r => r.SaveChanges(default)).Returns(Task.CompletedTask);

        var req = new UpdateUserPreferencesRequest { LastSelectedClientId = clientId };
        var sut = CreateSut();
        await sut.Update(_userId, req, default);

        _repoMock.Verify(r => r.Add(It.IsAny<UserPreferences>(), default), Times.Never);
        _repoMock.Verify(r => r.SaveChanges(default), Times.Once);
    }

    [Fact]
    public async Task Update_UnknownClientId_ThrowsKeyNotFoundException()
    {
        var clientId = Guid.NewGuid();
        _clientsMock.Setup(c => c.GetById(clientId, _userId, default)).ReturnsAsync((Client?)null);

        var req = new UpdateUserPreferencesRequest { LastSelectedClientId = clientId };
        var sut = CreateSut();
        await sut.Invoking(s => s.Update(_userId, req, default))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    private Client MakeClient(Guid id)
    {
        SetupClock();
        var client = Client.Create(
            _userId, "TestCo", "Tech", "t@t.com",
            null, null, null, "violet", _clockMock.Object);
        return client;
    }
}
