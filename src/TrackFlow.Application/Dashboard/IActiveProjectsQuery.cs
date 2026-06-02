using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Dashboard;

public interface IActiveProjectsQuery
{
    Task<IReadOnlyList<ActiveProjectDto>> ExecuteAsync(
        Guid userId, string ianaTz, IClock clock, CancellationToken ct);
}
