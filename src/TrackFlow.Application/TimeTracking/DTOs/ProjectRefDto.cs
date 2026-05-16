namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record ProjectRefDto(Guid Id, string Name, string Color);
public sealed record TaskRefDto(Guid Id, string Name);
