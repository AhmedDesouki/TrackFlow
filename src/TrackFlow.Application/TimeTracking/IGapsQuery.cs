using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public interface IGapsQuery
{
    Task<IReadOnlyList<GapSuggestionDto>> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct);
    Task DismissAsync(Guid userId, string gapKey, string timeZoneId, CancellationToken ct);
}
