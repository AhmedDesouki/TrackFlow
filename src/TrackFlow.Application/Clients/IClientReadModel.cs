using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

public interface IClientReadModel
{
    Task<IReadOnlyList<ClientListItemDto>> List(Guid userId, string? search, CancellationToken ct);
    Task<ClientWithStatsDto?> GetWithStats(Guid userId, Guid clientId, CancellationToken ct);
}
