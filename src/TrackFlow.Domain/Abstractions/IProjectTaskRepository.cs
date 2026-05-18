using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Abstractions;

public interface IProjectTaskRepository
{
    Task<ProjectTask?> GetByIdAsync(Guid taskId, Guid userId, CancellationToken ct);
    Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(Guid projectId, Guid userId, CancellationToken ct);
    Task<bool> NameExistsForProject(Guid projectId, string trimmedNameCaseFolded, Guid? excludeTaskId, CancellationToken ct);
    Task<IReadOnlyList<ProjectTask>> ListByProjectIds(IEnumerable<Guid> projectIds, CancellationToken ct);
    Task AddAsync(ProjectTask task, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
