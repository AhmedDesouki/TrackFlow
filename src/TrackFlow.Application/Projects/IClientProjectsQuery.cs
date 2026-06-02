using TrackFlow.Application.Projects.DTOs;

namespace TrackFlow.Application.Projects;

public interface IClientProjectsQuery
{
    Task<IReadOnlyList<ProjectDto>> Run(Guid userId, Guid clientId, bool showArchived, CancellationToken ct);
    Task<ProjectDto?> GetSingle(Guid userId, Guid projectId, CancellationToken ct);
}
