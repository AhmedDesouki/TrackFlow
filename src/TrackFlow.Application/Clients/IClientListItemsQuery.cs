using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

public interface IClientListItemsQuery
{
    Task<IReadOnlyList<ClientListItemDto>> Run(Guid userId, string? search, CancellationToken ct);
}
