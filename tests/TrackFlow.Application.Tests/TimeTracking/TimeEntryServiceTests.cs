using FluentAssertions;
using FluentValidation;
using Moq;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Application.TimeTracking.Overlap;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Tests.TimeTracking;

public sealed class TimeEntryServiceTests
{
    private readonly Mock<ITimeEntryProjection> _projectionMock = new();
    private readonly Mock<ITimeEntryRepository> _repoMock = new();
    private readonly Mock<IProjectRepository> _projectsMock = new();
    private readonly Mock<IActiveTimerRepository> _timersMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateOnly _today = new(2026, 5, 16);

    private TimeEntryService CreateSut() => new(
        _projectionMock.Object,
        _repoMock.Object,
        _projectsMock.Object,
        new EntryOverlapDetector(_repoMock.Object, _timersMock.Object),
        _clockMock.Object);

    private static TimeEntryDto MakeDto(DateTimeOffset start) => new(
        Guid.NewGuid(), start, start.AddHours(1), 3600, "work", null, null, false, null, null);

    // ── ListByLocalDayAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task ListByLocalDayAsync_ReturnsProjectionResult()
    {
        var expected = new List<TimeEntryDto>
        {
            MakeDto(new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero)),
            MakeDto(new DateTimeOffset(2026, 5, 16, 8, 0, 0, TimeSpan.Zero)),
        };

        _projectionMock
            .Setup(p => p.ListInUtcWindowAsync(
                _userId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await CreateSut().ListByLocalDayAsync(_userId, _today, "UTC", CancellationToken.None);

        result.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task ListByLocalDayAsync_ComputesCorrectUtcWindowForUtc()
    {
        DateTimeOffset capturedFrom = default;
        DateTimeOffset capturedTo = default;

        _projectionMock
            .Setup(p => p.ListInUtcWindowAsync(
                _userId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .Callback<Guid, DateTimeOffset, DateTimeOffset, CancellationToken>((_, f, t, _) =>
            {
                capturedFrom = f;
                capturedTo = t;
            })
            .ReturnsAsync(Array.Empty<TimeEntryDto>());

        await CreateSut().ListByLocalDayAsync(_userId, _today, "UTC", CancellationToken.None);

        capturedFrom.Should().Be(new DateTimeOffset(2026, 5, 16, 0, 0, 0, TimeSpan.Zero));
        capturedTo.Should().Be(new DateTimeOffset(2026, 5, 17, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task ListByLocalDayAsync_OffsetTimeZone_ShiftsWindow()
    {
        // UTC+5 zone: midnight local = 19:00 previous day UTC
        DateTimeOffset capturedFrom = default;

        _projectionMock
            .Setup(p => p.ListInUtcWindowAsync(
                _userId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .Callback<Guid, DateTimeOffset, DateTimeOffset, CancellationToken>((_, f, _, _) => capturedFrom = f)
            .ReturnsAsync(Array.Empty<TimeEntryDto>());

        await CreateSut().ListByLocalDayAsync(_userId, _today, "Asia/Tashkent", CancellationToken.None);

        // Asia/Tashkent is UTC+5, so 2026-05-16 00:00 local = 2026-05-15 19:00 UTC
        capturedFrom.UtcDateTime.Day.Should().Be(15);
        capturedFrom.UtcDateTime.Hour.Should().Be(19);
    }

    [Fact]
    public async Task ListByLocalDayAsync_UnknownTimeZone_ThrowsValidationException()
    {
        await CreateSut().Invoking(s =>
            s.ListByLocalDayAsync(_userId, _today, "Not/AReal_Zone", CancellationToken.None))
            .Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ListByLocalDayAsync_EmptyResult_ReturnsEmptyList()
    {
        _projectionMock
            .Setup(p => p.ListInUtcWindowAsync(
                _userId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<TimeEntryDto>());

        var result = await CreateSut().ListByLocalDayAsync(_userId, _today, "UTC", CancellationToken.None);

        result.Should().BeEmpty();
    }
}
