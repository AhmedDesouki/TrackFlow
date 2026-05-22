using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Application.Dashboard;

public interface IDaySummaryQuery
{
    Task<DaySummaryDto> ExecuteAsync(
        Guid userId, string ianaTz, int dailyHoursGoal,
        ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct);
}
