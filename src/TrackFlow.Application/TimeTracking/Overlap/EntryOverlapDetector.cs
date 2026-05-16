using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Application.TimeTracking.Overlap;

public sealed class EntryOverlapDetector(ITimeEntryRepository entries, IActiveTimerRepository timers)
{
    public async Task<OverlapResult> CheckAsync(Guid userId, TimeRange candidate, Guid? excludeEntryId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (await entries.AnyOverlapAsync(userId, candidate, excludeEntryId, ct).ConfigureAwait(false))
            return OverlapResult.OverlapsEntry;

        var timer = await timers.GetByUserAsync(userId, ct).ConfigureAwait(false);
        if (timer is not null && timer.StartedAt < candidate.EndedAt)
            return OverlapResult.OverlapsTimer;

        return OverlapResult.None;
    }
}

public enum OverlapResult { None, OverlapsEntry, OverlapsTimer }
