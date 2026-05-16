using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Infrastructure.Queries;

public sealed class InsightsTodayQuery : IInsightsQuery
{
    public Task<InsightsSummaryDto> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = new InsightsSummaryDto(today, 0, 0, 0, 0.0, 0m, false, "USD");
        return Task.FromResult(result);
    }
}
