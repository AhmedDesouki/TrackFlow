using FluentAssertions;
using FluentValidation;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Application.TimeTracking.Overlap;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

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

    // ── CreateManualAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task CreateManualAsync_HappyPath_NonBillable_ReturnsDto()
    {
        SetupClock();
        SetupNoOverlap();
        var expectedDto = MakeDto(new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero));
        _projectionMock
            .Setup(p => p.GetEntryDtoAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        var dto = await CreateSut().CreateManualAsync(
            _userId,
            new CreateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero),
                "work", null, null, false, null),
            CancellationToken.None);

        dto.Should().Be(expectedDto);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateManualAsync_BillableWithRate_SnapshotsRate()
    {
        SetupClock();
        SetupNoOverlap();
        _projectionMock
            .Setup(p => p.GetEntryDtoAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeDto(DateTimeOffset.UtcNow));

        await CreateSut().CreateManualAsync(
            _userId,
            new CreateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero),
                null, null, null, true, 100m),
            CancellationToken.None);

        _repoMock.Verify(r => r.AddAsync(
            It.Is<TimeEntry>(e => e.IsBillable && e.HourlyRate != null && e.HourlyRate.Amount == 100m),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateManualAsync_BillableWithProjectRate_SnapshotsFromProject()
    {
        SetupClock();
        SetupNoOverlap();
        var projectId = Guid.NewGuid();
        var project = Project.Create(
            projectId,
            Guid.NewGuid(),
            "P",
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            new Money(150m, "USD"),
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            [],
            "violet",
            _clockMock.Object);
        _projectsMock
            .Setup(p => p.GetByIdAsync(projectId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        _projectionMock
            .Setup(p => p.GetEntryDtoAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeDto(DateTimeOffset.UtcNow));

        await CreateSut().CreateManualAsync(
            _userId,
            new CreateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero),
                null, projectId, null, true, null),
            CancellationToken.None);

        _repoMock.Verify(r => r.AddAsync(
            It.Is<TimeEntry>(e => e.IsBillable && e.HourlyRate != null && e.HourlyRate.Amount == 150m),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateManualAsync_OverlappingEntry_ThrowsOverlapException()
    {
        SetupClock();
        _repoMock
            .Setup(r => r.AnyOverlapAsync(_userId, It.IsAny<TimeRange>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);

        await CreateSut().Invoking(s => s.CreateManualAsync(
            _userId,
            new CreateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero),
                null, null, null, false, null),
            CancellationToken.None))
            .Should().ThrowAsync<OverlapException>();
    }

    [Fact]
    public async Task CreateManualAsync_EndedAtBeforeStartedAt_ThrowsDomainException()
    {
        SetupClock();
        SetupNoOverlap();

        // TimeRange constructor validates EndedAt > StartedAt, throws DomainException
        await CreateSut().Invoking(s => s.CreateManualAsync(
            _userId,
            new CreateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero), // end before start
                null, null, null, false, null),
            CancellationToken.None))
            .Should().ThrowAsync<DomainException>();
    }

    // ── SoftDeleteAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task SoftDeleteAsync_ValidEntry_Deletes()
    {
        SetupClock();
        var entry = CreateTestEntry();
        _repoMock
            .Setup(r => r.GetByIdAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);

        await CreateSut().SoftDeleteAsync(_userId, entry.Id, CancellationToken.None);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        entry.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task SoftDeleteAsync_CrossUser_ThrowsNotFoundException()
    {
        _repoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);

        await CreateSut().Invoking(s => s.SoftDeleteAsync(_userId, Guid.NewGuid(), CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    // ── EditAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task EditAsync_EntryNotFound_ThrowsNotFoundException()
    {
        _repoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);

        await CreateSut().Invoking(s => s.EditAsync(
            _userId, Guid.NewGuid(),
            new UpdateTimeEntryRequest(null, null, "updated", null, null, null, null),
            CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task EditAsync_DescriptionChangeOnly_NoOverlapCheckPerformed()
    {
        var entry = CreateTestEntry();
        _repoMock
            .Setup(r => r.GetByIdAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repoMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectionMock
            .Setup(p => p.GetEntryDtoAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeDto(entry.Range.StartedAt));

        await CreateSut().EditAsync(
            _userId, entry.Id,
            new UpdateTimeEntryRequest(null, null, "new description", null, null, null, null),
            CancellationToken.None);

        entry.Description.Should().Be("new description");
        _repoMock.Verify(
            r => r.AnyOverlapAsync(It.IsAny<Guid>(), It.IsAny<TimeRange>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EditAsync_IntervalChange_OverlapCheckedWithSelfExclude()
    {
        var entry = CreateTestEntry();
        _repoMock
            .Setup(r => r.GetByIdAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repoMock
            .Setup(r => r.AnyOverlapAsync(_userId, It.IsAny<TimeRange>(), entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);
        _repoMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectionMock
            .Setup(p => p.GetEntryDtoAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeDto(entry.Range.StartedAt));

        await CreateSut().EditAsync(
            _userId, entry.Id,
            new UpdateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 11, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 12, 0, 0, TimeSpan.Zero),
                null, null, null, null, null),
            CancellationToken.None);

        _repoMock.Verify(
            r => r.AnyOverlapAsync(_userId, It.IsAny<TimeRange>(), entry.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EditAsync_IntervalChangeWithOverlap_ThrowsOverlapException()
    {
        var entry = CreateTestEntry();
        _repoMock
            .Setup(r => r.GetByIdAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repoMock
            .Setup(r => r.AnyOverlapAsync(_userId, It.IsAny<TimeRange>(), entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);

        await CreateSut().Invoking(s => s.EditAsync(
            _userId, entry.Id,
            new UpdateTimeEntryRequest(
                new DateTimeOffset(2026, 5, 16, 11, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 5, 16, 12, 0, 0, TimeSpan.Zero),
                null, null, null, null, null),
            CancellationToken.None))
            .Should().ThrowAsync<OverlapException>();
    }

    [Fact]
    public async Task EditAsync_HourlyRateChange_RecomputesEarnings()
    {
        SetupClock();
        var range = new TimeRange(
            new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero));
        var entry = TimeEntry.CreateManual(_userId, range, "work", null, null, true, new Money(50m, "USD"), _clockMock.Object);

        _repoMock
            .Setup(r => r.GetByIdAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repoMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectionMock
            .Setup(p => p.GetEntryDtoAsync(entry.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeDto(entry.Range.StartedAt));

        await CreateSut().EditAsync(
            _userId, entry.Id,
            new UpdateTimeEntryRequest(null, null, null, null, null, true, 100m),
            CancellationToken.None);

        entry.HourlyRate!.Amount.Should().Be(100m);
        entry.Earnings!.Amount.Should().BeApproximately(100m, 0.01m); // 1 h × $100/h
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private void SetupClock()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(DateTimeOffset.UtcNow);
    }

    private void SetupNoOverlap()
    {
        _repoMock
            .Setup(r => r.AnyOverlapAsync(_userId, It.IsAny<TimeRange>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _timersMock
            .Setup(t => t.GetByUserAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActiveTimer?)null);
        _repoMock
            .Setup(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repoMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private TimeEntry CreateTestEntry()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 5, 16, 12, 0, 0, TimeSpan.Zero));
        var range = new TimeRange(
            new DateTimeOffset(2026, 5, 16, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 5, 16, 10, 0, 0, TimeSpan.Zero));
        return TimeEntry.CreateManual(_userId, range, "test", null, null, false, null, _clockMock.Object);
    }
}
