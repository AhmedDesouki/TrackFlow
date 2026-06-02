using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.TimeTracking.Queries;

public sealed class TimerEventRepository(TrackFlowDbContext db) : ITimerEventRepository
{
    public Task AppendAsync(TimerEvent ev, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ev);
        db.TimerEvents.Add(ev);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<TimerEvent>> ListRecentAsync(
        Guid userId, DateTimeOffset sinceUtc, int top, CancellationToken ct) =>
        await db.TimerEvents
            .Where(e => e.UserId == userId && !e.IsDeleted && e.OccurredAt >= sinceUtc)
            .OrderByDescending(e => e.OccurredAt)
            .Take(top)
            .ToListAsync(ct)
            .ConfigureAwait(false);
}
