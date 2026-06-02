namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record ActivityEventDto(
    string Id,
    string Type,
    DateTimeOffset Timestamp,
    string Title,
    string Description,
    string? ProjectName,
    string? ClientName,
    long? DurationSeconds,
    bool? Billable,
    string? Severity);
