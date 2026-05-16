namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record TaskOptionDto(Guid Id, string Name, bool IsBillable);

public sealed record ProjectOptionDto(
    Guid Id,
    string Name,
    string? Client,
    string Color,
    decimal? DefaultRate,
    IReadOnlyList<TaskOptionDto> Tasks);
