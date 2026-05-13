namespace TrackFlow.Application.Health.Services;

public interface IDatabaseHealthChecker
{
    Task<(bool Connected, int LatencyMs)> CheckAsync(CancellationToken ct);
}
