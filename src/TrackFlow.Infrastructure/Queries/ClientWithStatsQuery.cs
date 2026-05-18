using Microsoft.EntityFrameworkCore;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class ClientWithStatsQuery : IClientWithStatsQuery
{
    private readonly TrackFlowDbContext _db;

    public ClientWithStatsQuery(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<bool> ExistsAsync(Guid clientId, Guid userId, CancellationToken ct) =>
        _db.Clients.AnyAsync(c => c.Id == clientId && c.UserId == userId && !c.IsDeleted, ct);
}
