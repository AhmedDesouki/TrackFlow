namespace TrackFlow.Infrastructure.Queries;

public interface IClientWithStatsQuery
{
    Task<bool> ExistsAsync(Guid clientId, Guid userId, CancellationToken ct);
}
