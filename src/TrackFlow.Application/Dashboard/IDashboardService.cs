using TrackFlow.Application.Dashboard.DTOs;

namespace TrackFlow.Application.Dashboard;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(Guid userId, string? requestedTz, CancellationToken ct);
}
