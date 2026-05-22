using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Domain.Abstractions;

public interface ITimerEventRepository
{
    Task AppendAsync(TimerEvent ev, CancellationToken ct);
    Task<IReadOnlyList<TimerEvent>> ListRecentAsync(
        Guid userId, DateTimeOffset sinceUtc, int top, CancellationToken ct);
}
