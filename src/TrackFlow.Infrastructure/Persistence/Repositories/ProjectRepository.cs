using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Infrastructure.Persistence.Repositories;

public sealed class ProjectRepository : IProjectRepository
{
    private readonly TrackFlowDbContext _db;

    public ProjectRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<Project?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct) =>
        _db.Projects
            .Include(p => p.Tasks)
            .Where(p => p.Id == id && p.UserId == userId && !p.IsDeleted)
            .FirstOrDefaultAsync(ct);

    public Task<Project?> GetByIdWithTasks(Guid projectId, Guid ownerUserId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in T037");

    public Task<bool> NameExistsForClient(Guid clientId, string trimmedNameCaseFolded, Guid? excludeProjectId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in T037");

    public Task<bool> HasAnyTimeEntries(Guid projectId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in T037");

    public async Task<IReadOnlyList<Project>> ListByUserAsync(Guid userId, CancellationToken ct)
    {
        var list = await _db.Projects
            .Include(p => p.Tasks)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderBy(p => p.Name)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return list.AsReadOnly();
    }

    public async Task AddAsync(Project project, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(project);
        await _db.Projects.AddAsync(project, ct).ConfigureAwait(false);
    }

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}
