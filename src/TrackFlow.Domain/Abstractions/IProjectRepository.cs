using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Abstractions;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct);
    Task<Project?> GetByIdWithTasks(Guid projectId, Guid ownerUserId, CancellationToken ct);
    Task<IReadOnlyList<Project>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task<bool> NameExistsForClient(Guid clientId, string trimmedNameCaseFolded, Guid? excludeProjectId, CancellationToken ct);
    Task<bool> HasAnyTimeEntries(Guid projectId, CancellationToken ct);
    Task AddAsync(Project project, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
