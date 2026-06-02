using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Infrastructure.Persistence.Repositories;

public sealed class ProjectTaskRepository : IProjectTaskRepository
{
    private readonly TrackFlowDbContext _db;

    public ProjectTaskRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<ProjectTask?> GetByIdAsync(Guid taskId, Guid userId, CancellationToken ct) =>
        _db.ProjectTasks
            .Where(t => t.Id == taskId && !t.IsDeleted)
            .Join(
                _db.Projects.Where(p => p.UserId == userId && !p.IsDeleted),
                task => task.ProjectId,
                project => project.Id,
                (task, _) => task)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(
        Guid projectId, Guid userId, CancellationToken ct)
    {
        var list = await _db.ProjectTasks
            .Where(t => t.ProjectId == projectId && !t.IsDeleted)
            .Join(
                _db.Projects.Where(p => p.UserId == userId && !p.IsDeleted),
                task => task.ProjectId,
                project => project.Id,
                (task, _) => task)
            .OrderBy(t => t.Name)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return list.AsReadOnly();
    }

    public Task<bool> NameExistsForProject(Guid projectId, string trimmedNameCaseFolded, Guid? excludeTaskId, CancellationToken ct) =>
        _db.ProjectTasks
            .Where(t => t.ProjectId == projectId
                && !t.IsDeleted
                && EF.Functions.Collate(t.Name, "Latin1_General_CI_AS") == EF.Functions.Collate(trimmedNameCaseFolded, "Latin1_General_CI_AS")
                && (excludeTaskId == null || t.Id != excludeTaskId))
            .AnyAsync(ct);

    public async Task<IReadOnlyList<ProjectTask>> ListByProjectIds(IEnumerable<Guid> projectIds, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(projectIds);
        var ids = projectIds.ToList();
        var list = await _db.ProjectTasks
            .Where(t => ids.Contains(t.ProjectId) && !t.IsDeleted)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return list.AsReadOnly();
    }

    public async Task AddAsync(ProjectTask task, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(task);
        await _db.ProjectTasks.AddAsync(task, ct).ConfigureAwait(false);
    }

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
