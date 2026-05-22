namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record DashboardDto(
    DashboardActiveTimerDto? ActiveTimer,
    DaySummaryDto DaySummary,
    WeekSummaryDto WeekSummary,
    IReadOnlyList<ActiveProjectDto> ActiveProjects,
    IReadOnlyList<ActivityEventDto> RecentActivity);
