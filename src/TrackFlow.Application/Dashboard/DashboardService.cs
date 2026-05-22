using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Application.Preferences;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Dashboard;

public sealed class DashboardService : IDashboardService
{
    private readonly IActiveTimerRepository _activeTimers;
    private readonly IUserPreferencesService _prefs;
    private readonly IActiveTimerForDashboardProjection _activeTimerProj;
    private readonly IDaySummaryQuery _daySummary;
    private readonly IWeekSummaryQuery _weekSummary;
    private readonly IActiveProjectsQuery _activeProjects;
    private readonly IActivityFeedQuery _activityFeed;
    private readonly IClock _clock;

    public DashboardService(
        IActiveTimerRepository activeTimers,
        IUserPreferencesService prefs,
        IActiveTimerForDashboardProjection activeTimerProj,
        IDaySummaryQuery daySummary,
        IWeekSummaryQuery weekSummary,
        IActiveProjectsQuery activeProjects,
        IActivityFeedQuery activityFeed,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(activeTimers);
        ArgumentNullException.ThrowIfNull(prefs);
        ArgumentNullException.ThrowIfNull(activeTimerProj);
        ArgumentNullException.ThrowIfNull(daySummary);
        ArgumentNullException.ThrowIfNull(weekSummary);
        ArgumentNullException.ThrowIfNull(activeProjects);
        ArgumentNullException.ThrowIfNull(activityFeed);
        ArgumentNullException.ThrowIfNull(clock);

        _activeTimers = activeTimers;
        _prefs = prefs;
        _activeTimerProj = activeTimerProj;
        _daySummary = daySummary;
        _weekSummary = weekSummary;
        _activeProjects = activeProjects;
        _activityFeed = activityFeed;
        _clock = clock;
    }

    public async Task<DashboardDto> GetAsync(Guid userId, string? requestedTz, CancellationToken ct)
    {
        var prefs = await _prefs.GetForUser(userId, ct).ConfigureAwait(false);
        var ianaTz = ResolveTimeZone(requestedTz);
        var snapshotTimer = await _activeTimers.GetByUserAsync(userId, ct).ConfigureAwait(false);

        var activeTimerDto = await _activeTimerProj.ExecuteAsync(userId, _clock, ct).ConfigureAwait(false);
        var daySummary = await _daySummary.ExecuteAsync(userId, ianaTz, prefs.DailyHoursGoal, snapshotTimer, _clock, ct).ConfigureAwait(false);
        var weekSummary = await _weekSummary.ExecuteAsync(userId, ianaTz, snapshotTimer, _clock, ct).ConfigureAwait(false);
        var activeProjects = await _activeProjects.ExecuteAsync(userId, ianaTz, _clock, ct).ConfigureAwait(false);
        var activity = await _activityFeed.ExecuteAsync(userId, ianaTz, _clock, ct).ConfigureAwait(false);

        return new DashboardDto(activeTimerDto, daySummary, weekSummary, activeProjects, activity);
    }

    // TODO(Spec 005): extend chain to prefs.TimeZone once UserPreferencesDto exposes it
    private static string ResolveTimeZone(string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested) && IsValidTz(requested)) return requested!;
        return "UTC";
    }

    private static bool IsValidTz(string s)
    {
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(s); return true; }
        catch (TimeZoneNotFoundException) { return false; }
        catch (InvalidTimeZoneException) { return false; }
    }
}
