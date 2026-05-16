using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Infrastructure.Persistence.Repositories;

public sealed class ActiveTimerRepository : IActiveTimerRepository
{
    private readonly TrackFlowDbContext _db;

    public ActiveTimerRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<ActiveTimer?> GetByUserAsync(Guid userId, CancellationToken ct) =>
        _db.ActiveTimers
            .Where(t => t.UserId == userId && t.IsActive)
            .FirstOrDefaultAsync(ct);

    public Task<bool> AnyOverlapAsync(Guid userId, TimeRange candidate, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        // An active timer's "range" is StartedAt to candidate.EndedAt (open end).
        // Overlap: timer started before candidate ends AND candidate starts before timer would end.
        // Since timer has no EndedAt, treat its notional end as candidate.EndedAt for the query.
        return _db.ActiveTimers
            .Where(t => t.UserId == userId
                     && t.IsActive
                     && t.StartedAt < candidate.EndedAt)
            .AnyAsync(ct);
    }

    public async Task AddAsync(ActiveTimer timer, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timer);
        await _db.ActiveTimers.AddAsync(timer, ct).ConfigureAwait(false);
    }

    public Task RemoveAsync(ActiveTimer timer, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timer);
        _db.ActiveTimers.Remove(timer);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
