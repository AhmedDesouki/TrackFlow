using TrackFlow.Domain.Clients;

namespace TrackFlow.Domain.Abstractions;

public interface IClientRepository
{
    Task<Client?> GetById(Guid clientId, Guid ownerUserId, CancellationToken ct);
    Task<bool> NameExistsForUser(Guid ownerUserId, string trimmedNameCaseFolded, Guid? excludeClientId, CancellationToken ct);
    Task Add(Client client, CancellationToken ct);
    Task SaveChanges(CancellationToken ct);
}
