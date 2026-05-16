using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Abstractions;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct);
    Task<IReadOnlyList<Project>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task AddAsync(Project project, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
