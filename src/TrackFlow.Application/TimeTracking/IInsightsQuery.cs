using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public interface IInsightsQuery
{
    Task<InsightsSummaryDto> ReadTodayAsync(Guid userId, string timeZoneId, CancellationToken ct);
}
