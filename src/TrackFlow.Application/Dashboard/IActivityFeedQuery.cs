using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Dashboard;

public interface IActivityFeedQuery
{
    Task<IReadOnlyList<ActivityEventDto>> ExecuteAsync(
        Guid userId, string ianaTz, IClock clock, CancellationToken ct);
}
