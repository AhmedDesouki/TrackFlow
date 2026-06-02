using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Infrastructure.Persistence.Repositories;

public sealed class GapDismissalRepository : IGapDismissalRepository
{
    private readonly TrackFlowDbContext _db;

    public GapDismissalRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<bool> ExistsAsync(Guid userId, string gapKey, DateOnly localDate, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(gapKey);
        return _db.GapDismissals
            .Where(d => d.UserId == userId
                     && d.GapKey == gapKey
                     && d.LocalDate == localDate
                     && !d.IsDeleted)
            .AnyAsync(ct);
    }

    public async Task AddAsync(GapDismissal dismissal, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dismissal);
        await _db.GapDismissals.AddAsync(dismissal, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<GapDismissal>> ListByUserDayAsync(
        Guid userId, DateOnly localDate, CancellationToken ct)
    {
        var list = await _db.GapDismissals
            .Where(d => d.UserId == userId && d.LocalDate == localDate && !d.IsDeleted)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return list.AsReadOnly();
    }

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
