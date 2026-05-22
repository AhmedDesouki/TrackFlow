using FluentAssertions;
using Moq;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Application.Preferences;
using TrackFlow.Application.Preferences.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.Tests.Dashboard;

public sealed class DashboardServiceTests
{
    private readonly Mock<IActiveTimerRepository> _activeTimers = new();
    private readonly Mock<IUserPreferencesService> _prefs = new();
    private readonly Mock<IActiveTimerForDashboardProjection> _activeTimerProj = new();
    private readonly Mock<IDaySummaryQuery> _daySummary = new();
    private readonly Mock<IWeekSummaryQuery> _weekSummary = new();
    private readonly Mock<IActiveProjectsQuery> _activeProjects = new();
    private readonly Mock<IActivityFeedQuery> _activityFeed = new();
    private readonly Mock<IClock> _clock = new();
    private readonly Guid _userId = Guid.NewGuid();

    private DashboardService CreateSut() => new(
        _activeTimers.Object,
        _prefs.Object,
        _activeTimerProj.Object,
        _daySummary.Object,
        _weekSummary.Object,
        _activeProjects.Object,
        _activityFeed.Object,
        _clock.Object);

    private static UserPreferencesDto DefaultPrefs() => new()
    {
        LastSelectedClientId = null,
        DailyHoursGoal = 8,
    };

    private static DaySummaryDto EmptyDaySummary() =>
        new(DateOnly.FromDateTime(DateTime.UtcNow), 0L, 0L, 0L, 0m, 0);

    private static WeekSummaryDto EmptyWeekSummary()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var breakdown = Enumerable.Range(0, 7)
            .Select(i => new DayBreakdownDto(today.AddDays(i - 6), 0L, 0L))
            .ToList()
            .AsReadOnly();
        return new WeekSummaryDto(today.AddDays(-6), today, 0L, 0L, 0L, 0m, breakdown);
    }

    private void SetupEmptyWorkspace(string tz = "UTC")
    {
        _prefs.Setup(p => p.GetForUser(_userId, default)).ReturnsAsync(DefaultPrefs());
        _activeTimers.Setup(r => r.GetByUserAsync(_userId, default)).ReturnsAsync((ActiveTimer?)null);
        _activeTimerProj.Setup(p => p.ExecuteAsync(_userId, _clock.Object, default))
            .ReturnsAsync((DashboardActiveTimerDto?)null);
        _daySummary.Setup(q => q.ExecuteAsync(_userId, tz, 8, null, _clock.Object, default))
            .ReturnsAsync(EmptyDaySummary());
        _weekSummary.Setup(q => q.ExecuteAsync(_userId, tz, null, _clock.Object, default))
            .ReturnsAsync(EmptyWeekSummary());
        _activeProjects.Setup(q => q.ExecuteAsync(_userId, tz, _clock.Object, default))
            .ReturnsAsync(Array.Empty<ActiveProjectDto>());
        _activityFeed.Setup(q => q.ExecuteAsync(_userId, tz, _clock.Object, default))
            .ReturnsAsync(Array.Empty<ActivityEventDto>());
    }

    [Fact]
    public async Task GetAsync_EmptyWorkspace_ReturnsZeroedDto()
    {
        SetupEmptyWorkspace();

        var sut = CreateSut();
        var result = await sut.GetAsync(_userId, null, default);

        result.ActiveTimer.Should().BeNull();
        result.DaySummary.TotalSeconds.Should().Be(0);
        result.WeekSummary.DailyBreakdown.Should().HaveCount(7);
        result.ActiveProjects.Should().BeEmpty();
        result.RecentActivity.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_ValidRequestedTz_PassesTzToHelpers()
    {
        const string tz = "America/New_York";
        SetupEmptyWorkspace(tz);

        var sut = CreateSut();
        await sut.GetAsync(_userId, tz, default);

        _daySummary.Verify(q => q.ExecuteAsync(_userId, tz, 8, null, _clock.Object, default), Times.Once);
        _weekSummary.Verify(q => q.ExecuteAsync(_userId, tz, null, _clock.Object, default), Times.Once);
        _activeProjects.Verify(q => q.ExecuteAsync(_userId, tz, _clock.Object, default), Times.Once);
        _activityFeed.Verify(q => q.ExecuteAsync(_userId, tz, _clock.Object, default), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Not/A/Timezone")]
    public async Task GetAsync_InvalidOrNullTz_FallsBackToUtc(string? badTz)
    {
        SetupEmptyWorkspace("UTC");

        var sut = CreateSut();
        await sut.GetAsync(_userId, badTz, default);

        _daySummary.Verify(q => q.ExecuteAsync(_userId, "UTC", 8, null, _clock.Object, default), Times.Once);
    }

    [Fact]
    public async Task GetAsync_PassesSnapshotTimerToBothSummaryQueries()
    {
        var timer = ActiveTimer.Start(
            _userId, null, null, "work", false, null, CreateFakeClock());

        _prefs.Setup(p => p.GetForUser(_userId, default)).ReturnsAsync(DefaultPrefs());
        _activeTimers.Setup(r => r.GetByUserAsync(_userId, default)).ReturnsAsync(timer);
        _activeTimerProj.Setup(p => p.ExecuteAsync(_userId, _clock.Object, default))
            .ReturnsAsync((DashboardActiveTimerDto?)null);
        _daySummary.Setup(q => q.ExecuteAsync(_userId, "UTC", 8, timer, _clock.Object, default))
            .ReturnsAsync(EmptyDaySummary());
        _weekSummary.Setup(q => q.ExecuteAsync(_userId, "UTC", timer, _clock.Object, default))
            .ReturnsAsync(EmptyWeekSummary());
        _activeProjects.Setup(q => q.ExecuteAsync(_userId, "UTC", _clock.Object, default))
            .ReturnsAsync(Array.Empty<ActiveProjectDto>());
        _activityFeed.Setup(q => q.ExecuteAsync(_userId, "UTC", _clock.Object, default))
            .ReturnsAsync(Array.Empty<ActivityEventDto>());

        var sut = CreateSut();
        await sut.GetAsync(_userId, null, default);

        _daySummary.Verify(q => q.ExecuteAsync(_userId, "UTC", 8, timer, _clock.Object, default), Times.Once);
        _weekSummary.Verify(q => q.ExecuteAsync(_userId, "UTC", timer, _clock.Object, default), Times.Once);
    }

    [Fact]
    public async Task GetAsync_PassesDailyHoursGoalFromPrefs()
    {
        var customPrefs = new UserPreferencesDto { LastSelectedClientId = null, DailyHoursGoal = 6 };
        _prefs.Setup(p => p.GetForUser(_userId, default)).ReturnsAsync(customPrefs);
        _activeTimers.Setup(r => r.GetByUserAsync(_userId, default)).ReturnsAsync((ActiveTimer?)null);
        _activeTimerProj.Setup(p => p.ExecuteAsync(_userId, _clock.Object, default))
            .ReturnsAsync((DashboardActiveTimerDto?)null);
        _daySummary.Setup(q => q.ExecuteAsync(_userId, "UTC", 6, null, _clock.Object, default))
            .ReturnsAsync(EmptyDaySummary());
        _weekSummary.Setup(q => q.ExecuteAsync(_userId, "UTC", null, _clock.Object, default))
            .ReturnsAsync(EmptyWeekSummary());
        _activeProjects.Setup(q => q.ExecuteAsync(_userId, "UTC", _clock.Object, default))
            .ReturnsAsync(Array.Empty<ActiveProjectDto>());
        _activityFeed.Setup(q => q.ExecuteAsync(_userId, "UTC", _clock.Object, default))
            .ReturnsAsync(Array.Empty<ActivityEventDto>());

        var sut = CreateSut();
        await sut.GetAsync(_userId, null, default);

        _daySummary.Verify(q => q.ExecuteAsync(_userId, "UTC", 6, null, _clock.Object, default), Times.Once);
    }

    [Fact]
    public async Task GetAsync_HelperThrows_PropagatesException()
    {
        _prefs.Setup(p => p.GetForUser(_userId, default)).ReturnsAsync(DefaultPrefs());
        _activeTimers.Setup(r => r.GetByUserAsync(_userId, default)).ReturnsAsync((ActiveTimer?)null);
        _activeTimerProj.Setup(p => p.ExecuteAsync(_userId, _clock.Object, default))
            .ThrowsAsync(new InvalidOperationException("DB down"));

        var sut = CreateSut();
        var act = () => sut.GetAsync(_userId, null, default);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("DB down");
    }

    private static IClock CreateFakeClock()
    {
        var mock = new Mock<IClock>();
        mock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero));
        return mock.Object;
    }
}
