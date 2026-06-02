using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Infrastructure.Persistence.Repositories;

public sealed class TimeEntryRepository : ITimeEntryRepository
{
    private readonly TrackFlowDbContext _db;

    public TimeEntryRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<TimeEntry?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct) =>
        _db.TimeEntries
            .Where(e => e.Id == id && e.UserId == userId && !e.IsDeleted)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<TimeEntry>> ListInUtcWindowAsync(
        Guid userId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct)
    {
        var list = await _db.TimeEntries
            .Where(e => e.UserId == userId
                     && !e.IsDeleted
                     && e.Range.StartedAt >= fromUtc
                     && e.Range.StartedAt < toUtc)
            .OrderBy(e => e.Range.StartedAt)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return list.AsReadOnly();
    }

    public Task<bool> AnyOverlapAsync(Guid userId, TimeRange candidate, Guid? excludeId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return _db.TimeEntries
            .Where(e => e.UserId == userId
                     && !e.IsDeleted
                     && (excludeId == null || e.Id != excludeId)
                     && e.Range.StartedAt < candidate.EndedAt
                     && e.Range.EndedAt > candidate.StartedAt)
            .AnyAsync(ct);
    }

    public async Task AddAsync(TimeEntry entry, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(entry);
        await _db.TimeEntries.AddAsync(entry, ct).ConfigureAwait(false);
    }

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
