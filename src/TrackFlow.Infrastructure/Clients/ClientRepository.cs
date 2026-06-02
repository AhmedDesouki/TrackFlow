using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Clients;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Clients;

public sealed class ClientRepository : IClientRepository
{
    private readonly TrackFlowDbContext _db;

    public ClientRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<Client?> GetById(Guid clientId, Guid ownerUserId, CancellationToken ct) =>
        _db.Clients
            .Where(c => c.Id == clientId && c.UserId == ownerUserId && !c.IsDeleted)
            .FirstOrDefaultAsync(ct);

    public Task<bool> NameExistsForUser(Guid ownerUserId, string trimmedNameCaseFolded, Guid? excludeClientId, CancellationToken ct) =>
        _db.Clients
            .Where(c => c.UserId == ownerUserId
                && !c.IsDeleted
                && EF.Functions.Collate(c.Name, "Latin1_General_CI_AS") == EF.Functions.Collate(trimmedNameCaseFolded, "Latin1_General_CI_AS")
                && (excludeClientId == null || c.Id != excludeClientId))
            .AnyAsync(ct);

    public async Task Add(Client client, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(client);
        await _db.Clients.AddAsync(client, ct).ConfigureAwait(false);
    }

    public Task SaveChanges(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
