using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

public interface IClientTimeSummaryQuery
{
    Task<ClientTimeSummaryDto?> Run(Guid userId, Guid clientId, CancellationToken ct);
}
