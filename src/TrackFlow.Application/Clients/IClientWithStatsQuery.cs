using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

public interface IClientWithStatsQuery
{
    Task<ClientWithStatsDto?> Run(Guid userId, Guid clientId, CancellationToken ct);
}
