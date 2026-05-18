using Microsoft.EntityFrameworkCore;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class ClientListItemsQuery : IClientListItemsQuery
{
    private readonly TrackFlowDbContext _db;

    public ClientListItemsQuery(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<int> CountAsync(Guid userId, CancellationToken ct) =>
        _db.Clients.CountAsync(c => c.UserId == userId && !c.IsDeleted, ct);
}
