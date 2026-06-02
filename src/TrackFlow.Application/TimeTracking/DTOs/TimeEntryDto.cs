namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record TimeEntryDto(
    Guid Id,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    long DurationSeconds,
    string Description,
    ProjectRefDto? Project,
    TaskRefDto? Task,
    bool IsBillable,
    decimal? HourlyRate,
    decimal? Earnings);
