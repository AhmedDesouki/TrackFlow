using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Abstractions;

public interface ITimeEntryRepository
{
    Task<TimeEntry?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct);
    Task<IReadOnlyList<TimeEntry>> ListInUtcWindowAsync(Guid userId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct);
    Task<bool> AnyOverlapAsync(Guid userId, TimeRange candidate, Guid? excludeId, CancellationToken ct);
    Task AddAsync(TimeEntry entry, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
