using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public sealed class GapsQuery : IGapsQuery
{
    public Task<IReadOnlyList<GapSuggestionDto>> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<GapSuggestionDto>>([]);

    public Task DismissAsync(Guid userId, string gapKey, string timeZoneId, CancellationToken ct) =>
        Task.CompletedTask;
}
