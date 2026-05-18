using FluentAssertions;
using FluentValidation;
using Moq;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Tests.TimeTracking;

public sealed class TimesheetServiceTests
{
    private readonly Mock<ITimesheetWeekQuery> _queryMock = new();
    private readonly Mock<ITimeEntryRepository> _entriesMock = new();
    private readonly Mock<IProjectRepository> _projectsMock = new();
    private readonly Mock<IProjectTaskRepository> _tasksMock = new();
    private readonly Mock<IClock> _clockMock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private static readonly DateTimeOffset Now = new(2026, 5, 19, 12, 0, 0, TimeSpan.Zero);

    public TimesheetServiceTests()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(Now);
        _entriesMock.Setup(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _entriesMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private TimesheetService CreateSut() => new(
        _queryMock.Object,
        _entriesMock.Object,
        _projectsMock.Object,
        _tasksMock.Object,
        _clockMock.Object);

    private TimeEntry EntryForProject(Guid projectId, DateTimeOffset start, string desc = "work")
    {
        var range = new TimeRange(start, start.AddHours(1));
        return TimeEntry.CreateManual(_userId, range, desc, projectId, null, false, null, _clockMock.Object);
    }

    private Project MakeProject(decimal? rate = null)
    {
        var r = rate.HasValue ? new Money(rate.Value, "USD") : null;
        return Project.Create(
            _userId,
            Guid.NewGuid(),
            "Test",
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            r,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            [],
            "violet",
            _clockMock.Object);
    }

    private static UpdateTimesheetCellRequest CellRequest(
        Guid projectId,
        decimal hours = 1m,
        Guid? taskId = null,
        int? confirmed = null) =>
        new(projectId, taskId, new DateOnly(2026, 5, 19), "UTC", hours, confirmed);

    // ── ReadWeekAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ReadWeekAsync_NonMonday_ThrowsValidationException()
    {
        var tuesday = new DateOnly(2026, 5, 19);
        await CreateSut().Invoking(s => s.ReadWeekAsync(_userId, tuesday, "UTC", CancellationToken.None))
            .Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ReadWeekAsync_UnknownTimeZone_ThrowsValidationException()
    {
        var monday = new DateOnly(2026, 5, 18);
        await CreateSut().Invoking(s => s.ReadWeekAsync(_userId, monday, "Not/AZone", CancellationToken.None))
            .Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ReadWeekAsync_HappyPath_DelegatesToQuery()
    {
        var monday = new DateOnly(2026, 5, 18);
        var expected = new TimesheetWeekDto(monday, ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"], []);
        _queryMock
            .Setup(q => q.ReadAsync(_userId, monday, It.IsAny<TimeZoneInfo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await CreateSut().ReadWeekAsync(_userId, monday, "UTC", CancellationToken.None);

        result.Should().BeSameAs(expected);
        _queryMock.Verify(q => q.ReadAsync(
            _userId, monday, It.IsAny<TimeZoneInfo>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── UpdateCellAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateCellAsync_QuarterHourRounding_0_1_RoundsToZero_ClearsCell()
    {
        var pid = Guid.NewGuid();
        _entriesMock
            .Setup(r => r.ListInUtcWindowAsync(_userId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await CreateSut().UpdateCellAsync(_userId, CellRequest(pid, hours: 0.1m), CancellationToken.None);

        result.HoursValue.Should().Be(0m);
        result.NewEntryId.Should().BeNull();
        _entriesMock.Verify(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateCellAsync_QuarterHourRounding_0_13_RoundsTo0_25()
    {
        var pid = Guid.NewGuid();
        _entriesMock
            .Setup(r => r.ListInUtcWindowAsync(_userId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _projectsMock.Setup(p => p.GetByIdAsync(pid, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeProject());

        var request = new UpdateTimesheetCellRequest(pid, null, new DateOnly(2026, 5, 19), "UTC", 0.13m, null);
        var result = await CreateSut().UpdateCellAsync(_userId, request, CancellationToken.None);

        result.HoursValue.Should().Be(0.25m);
        result.NewEntryId.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateCellAsync_HoursValueZero_SoftDeletesCandidates_ReturnsNullEntryId()
    {
        var pid = Guid.NewGuid();
        var start = new DateTimeOffset(2026, 5, 19, 9, 0, 0, TimeSpan.Zero);
        var candidate = EntryForProject(pid, start);
        _entriesMock
            .Setup(r => r.ListInUtcWindowAsync(_userId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([candidate]);

        var result = await CreateSut().UpdateCellAsync(_userId, CellRequest(pid, hours: 0m), CancellationToken.None);

        candidate.IsDeleted.Should().BeTrue();
        result.NewEntryId.Should().BeNull();
        result.HoursValue.Should().Be(0m);
        result.ReplacedEntryIds.Should().ContainSingle().Which.Should().Be(candidate.Id);
    }

    [Fact]
    public async Task UpdateCellAsync_MultipleEntries_WithoutConfirmation_ThrowsConfirmationRequiredException()
    {
        var pid = Guid.NewGuid();
        var start = new DateTimeOffset(2026, 5, 19, 9, 0, 0, TimeSpan.Zero);
        var a = EntryForProject(pid, start, "a");
        var b = EntryForProject(pid, start.AddHours(2), "b");
        _entriesMock
            .Setup(r => r.ListInUtcWindowAsync(_userId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([a, b]);

        var ex = await CreateSut().Invoking(s => s.UpdateCellAsync(
                _userId, CellRequest(pid, hours: 2m, confirmed: null), CancellationToken.None))
            .Should().ThrowAsync<ConfirmationRequiredException>();

        ex.Which.CandidateCount.Should().Be(2);
    }

    [Fact]
    public async Task UpdateCellAsync_MultipleEntries_WithCorrectConfirmation_SoftDeletesAndCreatesEntry()
    {
        var pid = Guid.NewGuid();
        var start = new DateTimeOffset(2026, 5, 19, 9, 0, 0, TimeSpan.Zero);
        var a = EntryForProject(pid, start, "alpha");
        var b = EntryForProject(pid, start.AddHours(2), "beta");
        _entriesMock
            .Setup(r => r.ListInUtcWindowAsync(_userId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([a, b]);
        _projectsMock.Setup(p => p.GetByIdAsync(pid, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeProject());

        var result = await CreateSut().UpdateCellAsync(
            _userId, CellRequest(pid, hours: 2m, confirmed: 2), CancellationToken.None);

        a.IsDeleted.Should().BeTrue();
        b.IsDeleted.Should().BeTrue();
        result.NewEntryId.Should().NotBeNull();
        result.ReplacedEntryIds.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateCellAsync_UnknownProject_ThrowsNotFoundException()
    {
        var pid = Guid.NewGuid();
        _entriesMock
            .Setup(r => r.ListInUtcWindowAsync(_userId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _projectsMock.Setup(p => p.GetByIdAsync(pid, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Project?)null);

        await CreateSut().Invoking(s => s.UpdateCellAsync(
                _userId, CellRequest(pid, hours: 1m), CancellationToken.None))
            .Should().ThrowAsync<NotFoundException>();
    }
}
