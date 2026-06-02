using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Abstractions;

public interface IActiveTimerRepository
{
    Task<ActiveTimer?> GetByUserAsync(Guid userId, CancellationToken ct);
    Task<bool> AnyOverlapAsync(Guid userId, TimeRange candidate, CancellationToken ct);
    Task AddAsync(ActiveTimer timer, CancellationToken ct);
    Task RemoveAsync(ActiveTimer timer, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>
    /// Atomically starts the timer only when no active timer exists for the user.
    /// Uses Serializable isolation to prevent duplicate concurrent starts.
    /// Returns true if the timer was inserted, false if one already existed.
    /// </summary>
    Task<bool> AddIfNoneActiveAsync(ActiveTimer timer, CancellationToken ct);
}
