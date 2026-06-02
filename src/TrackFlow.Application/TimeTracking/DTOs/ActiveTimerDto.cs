namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record ActiveTimerDto(
    Guid Id,
    bool IsRunning,
    DateTimeOffset StartedAt,
    long ElapsedSeconds,
    string Description,
    ProjectRefDto? Project,
    TaskRefDto? Task,
    bool IsBillable,
    decimal? HourlyRate);
