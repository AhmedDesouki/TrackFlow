using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Infrastructure.Queries;

public sealed class GapsTodayQuery : IGapsQuery
{
    private readonly IGapDismissalRepository _dismissals;

    public GapsTodayQuery(IGapDismissalRepository dismissals)
    {
        ArgumentNullException.ThrowIfNull(dismissals);
        _dismissals = dismissals;
    }

    public Task<IReadOnlyList<GapSuggestionDto>> ReadTodayAsync(
        Guid userId, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);
        IReadOnlyList<GapSuggestionDto> empty = [];
        return Task.FromResult(empty);
    }

    public Task DismissAsync(Guid userId, string gapKey, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(gapKey);
        ArgumentNullException.ThrowIfNull(timeZoneId);
        return Task.CompletedTask;
    }
}
