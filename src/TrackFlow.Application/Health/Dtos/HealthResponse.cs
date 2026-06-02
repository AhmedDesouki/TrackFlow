namespace TrackFlow.Application.Health.Dtos;

public sealed record HealthResponse(
    string Status,
    DateTimeOffset Timestamp,
    DatabaseHealth Database);

public sealed record DatabaseHealth(bool Connected, int LatencyMs);
