using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.Projects;

public interface IProjectReader
{
    Task<IReadOnlyList<ProjectOptionDto>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task<ProjectOptionDto?> GetByIdAsync(Guid projectId, Guid userId, CancellationToken ct);
}
