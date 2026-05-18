using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Clients;

public sealed class ClientService : IClientService
{
    private readonly IClientRepository _clients;

    public ClientService(IClientRepository clients)
    {
        ArgumentNullException.ThrowIfNull(clients);
        _clients = clients;
    }

    public async Task EnsureOwnerAsync(Guid clientId, Guid userId, CancellationToken ct)
    {
        var client = await _clients.GetById(clientId, userId, ct).ConfigureAwait(false);
        if (client is null)
            throw new KeyNotFoundException($"Client {clientId} not found.");
    }
}
