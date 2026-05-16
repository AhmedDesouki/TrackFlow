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
}
