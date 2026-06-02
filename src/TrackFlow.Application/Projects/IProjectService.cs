using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectOptionDto>> ListAsync(Guid userId, CancellationToken ct, bool includeInactive = false);
    Task<ProjectDto> Create(Guid userId, Guid clientId, DTOs.CreateProjectRequest req, CancellationToken ct);
    Task<ProjectDto> Update(Guid userId, Guid projectId, DTOs.UpdateProjectRequest req, CancellationToken ct);
    Task<ProjectDto?> GetById(Guid userId, Guid projectId, CancellationToken ct);
    Task SoftDeleteAsync(Guid userId, Guid projectId, CancellationToken ct);
}
