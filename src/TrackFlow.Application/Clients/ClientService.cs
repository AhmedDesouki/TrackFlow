using TrackFlow.Application.Clients.DTOs;
using TrackFlow.Application.Clients.Exceptions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Clients;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Application.Clients;

public sealed class ClientService : IClientService
{
    private readonly IClientRepository _clients;
    private readonly IClientWithStatsQuery _statsQuery;
    private readonly IClientListItemsQuery _listQuery;
    private readonly IClock _clock;

    public ClientService(
        IClientRepository clients,
        IClientWithStatsQuery statsQuery,
        IClientListItemsQuery listQuery,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clients);
        ArgumentNullException.ThrowIfNull(statsQuery);
        ArgumentNullException.ThrowIfNull(listQuery);
        ArgumentNullException.ThrowIfNull(clock);
        _clients = clients;
        _statsQuery = statsQuery;
        _listQuery = listQuery;
        _clock = clock;
    }

    public async Task<ClientWithStatsDto> Create(Guid userId, CreateClientRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var trimmedName = req.Name.Trim();

        if (await _clients.NameExistsForUser(userId, trimmedName, null, ct).ConfigureAwait(false))
            throw new DuplicateClientNameException(trimmedName);

        var avatarColor = req.AvatarColor;
        if (string.IsNullOrEmpty(avatarColor))
        {
            var existingColors = (await _listQuery.Run(userId, null, ct).ConfigureAwait(false))
                .Select(c => c.AvatarColor)
                .ToList();
            avatarColor = ColorAccentRotation.NextAvailable(existingColors);
        }

        var client = Client.Create(
            userId,
            req.Name,
            req.Industry,
            req.Email,
            req.Phone,
            req.Website,
            req.Notes,
            avatarColor,
            _clock);

        await _clients.Add(client, ct).ConfigureAwait(false);
        await _clients.SaveChanges(ct).ConfigureAwait(false);

        return (await _statsQuery.Run(userId, client.Id, ct).ConfigureAwait(false))!;
    }

    public async Task<ClientWithStatsDto> Update(Guid userId, Guid clientId, UpdateClientRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var client = await _clients.GetById(clientId, userId, ct).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Client {clientId} not found.");

        if (req.Name is not null)
        {
            var trimmedName = req.Name.Trim();
            if (await _clients.NameExistsForUser(userId, trimmedName, clientId, ct).ConfigureAwait(false))
                throw new DuplicateClientNameException(trimmedName);
            client.Rename(req.Name, _clock);
        }

        if (req.Email is not null || req.Phone is not null || req.Website is not null || req.Notes is not null)
            client.UpdateContact(req.Email, req.Phone, req.Website, req.Notes, _clock);

        await _clients.SaveChanges(ct).ConfigureAwait(false);

        return (await _statsQuery.Run(userId, clientId, ct).ConfigureAwait(false))!;
    }

    public Task<ClientWithStatsDto?> GetById(Guid userId, Guid clientId, CancellationToken ct) =>
        _statsQuery.Run(userId, clientId, ct);
}
