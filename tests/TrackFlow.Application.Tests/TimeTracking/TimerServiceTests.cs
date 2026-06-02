using FluentAssertions;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Tests.TimeTracking;

public sealed class TimerServiceTests
{
    private readonly Mock<IActiveTimerRepository> _timersMock = new();
    private readonly Mock<ITimeEntryRepository> _entriesMock = new();
    private readonly Mock<IProjectRepository> _projectsMock = new();
    private readonly Mock<ITimerEventRepository> _timerEventsMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Mock<ITimerProjection> _projectionMock = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTimeOffset _now = new(2026, 5, 16, 12, 0, 0, TimeSpan.Zero);

    private TimerService CreateSut() => new(
        _timersMock.Object,
        _entriesMock.Object,
        _projectsMock.Object,
        _timerEventsMock.Object,
        _clockMock.Object,
        _projectionMock.Object);

    private void SetupClock(DateTimeOffset? at = null)
    {
        _clockMock.Setup(c => c.UtcNow).Returns(at ?? _now);
    }

    private ActiveTimerDto MakeTimerDto(Guid id) => new(
        id, true,
        _now.AddMinutes(-5),
        300,
        "work",
        null, null, false, null);

    private TimeEntryDto MakeEntryDto(Guid id) => new(
        id,
        _now.AddMinutes(-5), _now, 300,
        "work", null, null, false, null, null);

    // ── GetActiveAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetActiveAsync_DelegatesProjection()
    {
        var expected = MakeTimerDto(Guid.NewGuid());
        _projectionMock
            .Setup(p => p.GetActiveTimerDtoAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var dto = await CreateSut().GetActiveAsync(_userId, CancellationToken.None);

        dto.Should().Be(expected);
    }

    [Fact]
    public async Task GetActiveAsync_NoTimer_ReturnsNull()
    {
        _projectionMock
            .Setup(p => p.GetActiveTimerDtoAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimerDto?)null);

        var dto = await CreateSut().GetActiveAsync(_userId, CancellationToken.None);

        dto.Should().BeNull();
    }

    // ── StartAsync ────────────────────────────────────────────────────────────

    [Fact]
    public async Task StartAsync_NoExistingTimer_CreatesAndReturnsDto()
    {
        SetupClock();
        var newId = Guid.NewGuid();
        var expected = MakeTimerDto(newId);

        _timersMock
            .Setup(t => t.AddIfNoneActiveAsync(It.IsAny<ActiveTimer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _projectionMock
            .Setup(p => p.GetActiveTimerDtoAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var (dto, created) = await CreateSut().StartAsync(
            _userId,
            new StartTimerRequest(null, null, null, false),
            CancellationToken.None);

        created.Should().BeTrue();
        dto.Should().Be(expected);
        _timersMock.Verify(
            t => t.AddIfNoneActiveAsync(It.Is<ActiveTimer>(a => a.UserId == _userId), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StartAsync_WithExistingTimer_ReturnsExistingDtoWithCreatedFalse()
    {
        SetupClock();
        var existingDto = MakeTimerDto(Guid.NewGuid());

        _timersMock
            .Setup(t => t.AddIfNoneActiveAsync(It.IsAny<ActiveTimer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _projectionMock
            .Setup(p => p.GetActiveTimerDtoAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingDto);

        var (dto, created) = await CreateSut().StartAsync(
            _userId,
            new StartTimerRequest(null, null, null, false),
            CancellationToken.None);

        created.Should().BeFalse();
        dto.Should().Be(existingDto);
    }

    [Fact]
    public async Task StartAsync_WithBillableAndProject_SnapshotsProjectRate()
    {
        SetupClock();
        var projectId = Guid.NewGuid();
        var project = Project.Create(
            projectId,
            Guid.NewGuid(),
            "Proj",
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            new Money(120m, "USD"),
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            [],
            "violet",
            _clockMock.Object);

        _projectsMock
            .Setup(r => r.GetByIdAsync(projectId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        _timersMock
            .Setup(t => t.AddIfNoneActiveAsync(It.IsAny<ActiveTimer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _projectionMock
            .Setup(p => p.GetActiveTimerDtoAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActiveTimerDto(Guid.NewGuid(), true, _now, 0, "", null, null, true, 120m));

        var (dto, created) = await CreateSut().StartAsync(
            _userId,
            new StartTimerRequest(projectId, null, "coding", true),
            CancellationToken.None);

        created.Should().BeTrue();
        _timersMock.Verify(
            t => t.AddIfNoneActiveAsync(
                It.Is<ActiveTimer>(a => a.IsBillable && a.HourlyRate != null && a.HourlyRate.Amount == 120m),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StartAsync_BillableWithNoRateAndNoProject_ThrowsDomainException()
    {
        SetupClock();
        _timersMock
            .Setup(t => t.AddIfNoneActiveAsync(It.IsAny<ActiveTimer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Billable=true, no ProjectId, no HourlyRate → domain throws
        await CreateSut().Invoking(s =>
            s.StartAsync(_userId, new StartTimerRequest(null, null, null, true), CancellationToken.None))
            .Should().ThrowAsync<DomainException>();
    }

    // ── StopAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task StopAsync_ActiveTimer_BuildsEntryWithCorrectEndedAt()
    {
        SetupClock(_now);
        var startedAt = _now.AddMinutes(-10);
        var timerId = Guid.NewGuid();
        var timer = CreateStartedTimer(timerId, startedAt);

        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(timer);
        _timersMock
            .Setup(t => t.RemoveAsync(timer, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _timersMock
            .Setup(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _entriesMock
            .Setup(e => e.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var expectedDto = MakeEntryDto(Guid.NewGuid());
        _projectionMock
            .Setup(p => p.GetTimeEntryDtoAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        var dto = await CreateSut().StopAsync(_userId, CancellationToken.None);

        dto.Should().Be(expectedDto);
        _entriesMock.Verify(
            e => e.AddAsync(It.Is<TimeEntry>(t => t.Range.EndedAt == _now), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StopAsync_NoActiveTimer_ThrowsNotFoundException()
    {
        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);

        await CreateSut().Invoking(s => s.StopAsync(_userId, CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task StopAsync_ZeroElapsed_ThrowsZeroElapsedDomainException()
    {
        // Clock is exactly at StartedAt
        SetupClock(_now);
        var timer = CreateStartedTimer(Guid.NewGuid(), _now);

        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(timer);

        await CreateSut().Invoking(s => s.StopAsync(_userId, CancellationToken.None))
            .Should().ThrowAsync<ZeroElapsedDomainException>();
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_PreservesStartedAt()
    {
        SetupClock(_now);
        var originalStart = _now.AddHours(-1);
        var timer = CreateStartedTimer(Guid.NewGuid(), originalStart);

        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(timer);
        _timersMock
            .Setup(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectionMock
            .Setup(p => p.GetActiveTimerDtoAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActiveTimerDto(timer.Id, true, originalStart, 3600, "updated", null, null, false, null));

        var dto = await CreateSut().UpdateAsync(
            _userId,
            new UpdateTimerRequest("updated", null, null, null, null),
            CancellationToken.None);

        dto.StartedAt.Should().Be(originalStart);
    }

    [Fact]
    public async Task UpdateAsync_NoActiveTimer_ThrowsNotFoundException()
    {
        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);

        await CreateSut().Invoking(s =>
            s.UpdateAsync(_userId, new UpdateTimerRequest(null, null, null, null, null), CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private ActiveTimer CreateStartedTimer(Guid id, DateTimeOffset startedAt)
    {
        _clockMock.Setup(c => c.UtcNow).Returns(startedAt);
        var timer = ActiveTimer.Start(_userId, null, null, "", false, null, _clockMock.Object);
        // Restore clock to _now for subsequent calls
        _clockMock.Setup(c => c.UtcNow).Returns(_now);
        return timer;
    }
}
