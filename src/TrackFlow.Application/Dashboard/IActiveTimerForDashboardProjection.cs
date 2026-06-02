using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Dashboard;

public interface IActiveTimerForDashboardProjection
{
    Task<DashboardActiveTimerDto?> ExecuteAsync(
        Guid userId, IClock clock, CancellationToken ct);
}
