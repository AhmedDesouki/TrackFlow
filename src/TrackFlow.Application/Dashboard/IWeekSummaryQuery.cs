using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.Application.Dashboard;

public interface IWeekSummaryQuery
{
    Task<WeekSummaryDto> ExecuteAsync(
        Guid userId, string ianaTz,
        ActiveTimer? snapshotTimer, IClock clock, CancellationToken ct);
}
