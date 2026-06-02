using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

public interface IClientService
{
    Task<ClientWithStatsDto> Create(Guid userId, CreateClientRequest req, CancellationToken ct);
    Task<ClientWithStatsDto> Update(Guid userId, Guid clientId, UpdateClientRequest req, CancellationToken ct);
    Task<ClientWithStatsDto?> GetById(Guid userId, Guid clientId, CancellationToken ct);
}
