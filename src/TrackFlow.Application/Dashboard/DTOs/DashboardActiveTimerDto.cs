namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record DashboardActiveTimerDto(
    Guid Id,
    Guid? ProjectId,
    string? ProjectName,
    string? ClientName,
    string Description,
    DateTimeOffset StartedAt,
    long ElapsedSeconds,
    bool Billable,
    decimal HourlyRate);
