namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record TimesheetRowDto(
    ProjectRefDto Project,
    TaskRefDto? Task,
    IReadOnlyList<decimal> Hours,
    bool IsBillable);

public sealed record TimesheetWeekDto(
    DateOnly WeekStarting,
    IReadOnlyList<string> Days,
    IReadOnlyList<TimesheetRowDto> Rows);
