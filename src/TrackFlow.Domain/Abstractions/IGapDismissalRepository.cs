using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Domain.Abstractions;

public interface IGapDismissalRepository
{
    Task<bool> ExistsAsync(Guid userId, string gapKey, DateOnly localDate, CancellationToken ct);
    Task AddAsync(GapDismissal dismissal, CancellationToken ct);
    Task<IReadOnlyList<GapDismissal>> ListByUserDayAsync(Guid userId, DateOnly localDate, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
