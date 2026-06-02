using FluentAssertions;
using Moq;
using TrackFlow.Application.TimeTracking.Overlap;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Tests.TimeTracking;

public sealed class EntryOverlapDetectorTests
{
    private readonly Mock<ITimeEntryRepository> _entryRepoMock = new();
    private readonly Mock<IActiveTimerRepository> _timerRepoMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private static readonly TimeRange Candidate = new(
        new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero));

    private EntryOverlapDetector CreateSut() =>
        new(_entryRepoMock.Object, _timerRepoMock.Object);

    [Fact]
    public async Task CheckAsync_NoOverlap_ReturnsNone()
    {
        _entryRepoMock
            .Setup(r => r.AnyOverlapAsync(_userId, Candidate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _timerRepoMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);

        var result = await CreateSut().CheckAsync(_userId, Candidate, null, CancellationToken.None);

        result.Should().Be(OverlapResult.None);
    }

    [Fact]
    public async Task CheckAsync_EntryOverlap_ReturnsOverlapsEntry()
    {
        _entryRepoMock
            .Setup(r => r.AnyOverlapAsync(_userId, Candidate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await CreateSut().CheckAsync(_userId, Candidate, null, CancellationToken.None);

        result.Should().Be(OverlapResult.OverlapsEntry);
    }

    [Fact]
    public async Task CheckAsync_TimerStartedBeforeCandidateEnds_ReturnsOverlapsTimer()
    {
        _entryRepoMock
            .Setup(r => r.AnyOverlapAsync(_userId, Candidate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Timer started at 09:30 — overlaps candidate [09:00, 10:00)
        var clock = new Mock<IClock>();
        clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 5, 16, 9, 30, 0, TimeSpan.Zero));
        var timer = ActiveTimer.Start(_userId, null, null, "", false, null, clock.Object);

        _timerRepoMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(timer);

        var result = await CreateSut().CheckAsync(_userId, Candidate, null, CancellationToken.None);

        result.Should().Be(OverlapResult.OverlapsTimer);
    }

    [Fact]
    public async Task CheckAsync_TimerStartedAfterCandidateEnds_ReturnsNone()
    {
        _entryRepoMock
            .Setup(r => r.AnyOverlapAsync(_userId, Candidate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Timer started at 11:00 — after candidate ends at 10:00
        var clock = new Mock<IClock>();
        clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 5, 16, 11, 0, 0, TimeSpan.Zero));
        var timer = ActiveTimer.Start(_userId, null, null, "", false, null, clock.Object);

        _timerRepoMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(timer);

        var result = await CreateSut().CheckAsync(_userId, Candidate, null, CancellationToken.None);

        result.Should().Be(OverlapResult.None);
    }

    [Fact]
    public async Task CheckAsync_WithExcludeId_SkipsSelfEntry()
    {
        var excludeId = Guid.NewGuid();

        _entryRepoMock
            .Setup(r => r.AnyOverlapAsync(_userId, Candidate, excludeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false); // excluded

        _timerRepoMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);

        var result = await CreateSut().CheckAsync(_userId, Candidate, excludeId, CancellationToken.None);

        result.Should().Be(OverlapResult.None);
        _entryRepoMock.Verify(
            r => r.AnyOverlapAsync(_userId, Candidate, excludeId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CheckAsync_EntryOverlapTakesPrecedenceOverTimer()
    {
        // Both overlap — entry check comes first, timer not even checked
        _entryRepoMock
            .Setup(r => r.AnyOverlapAsync(_userId, Candidate, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await CreateSut().CheckAsync(_userId, Candidate, null, CancellationToken.None);

        result.Should().Be(OverlapResult.OverlapsEntry);
        _timerRepoMock.Verify(
            t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
