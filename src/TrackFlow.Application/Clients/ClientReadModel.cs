using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

public sealed class ClientReadModel : IClientReadModel
{
    private readonly IClientListItemsQuery _listQuery;
    private readonly IClientWithStatsQuery _statsQuery;

    public ClientReadModel(IClientListItemsQuery listQuery, IClientWithStatsQuery statsQuery)
    {
        ArgumentNullException.ThrowIfNull(listQuery);
        ArgumentNullException.ThrowIfNull(statsQuery);
        _listQuery = listQuery;
        _statsQuery = statsQuery;
    }

    public Task<IReadOnlyList<ClientListItemDto>> List(Guid userId, string? search, CancellationToken ct) =>
        _listQuery.Run(userId, search, ct);

    public Task<ClientWithStatsDto?> GetWithStats(Guid userId, Guid clientId, CancellationToken ct) =>
        _statsQuery.Run(userId, clientId, ct);
}
