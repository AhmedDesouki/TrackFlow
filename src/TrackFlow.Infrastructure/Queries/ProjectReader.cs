using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Projects;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Projects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class ProjectReader : IProjectReader
{
    private readonly TrackFlowDbContext _db;

    public ProjectReader(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<ProjectOptionDto>> ListByUserAsync(Guid userId, CancellationToken ct, bool includeInactive = false)
    {
        var query = _db.Projects
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .Where(p => _db.Clients.Any(c => c.Id == p.ClientId && !c.IsDeleted));

        if (!includeInactive)
            query = query.Where(p => p.Status == ProjectStatus.Active || p.Status == ProjectStatus.OnHold);

        var list = await query
            .OrderBy(p => _db.Clients
                .Where(c => c.Id == p.ClientId)
                .Select(c => c.Name)
                .FirstOrDefault())
            .ThenBy(p => p.Name)
            .Select(p => new ProjectOptionDto(
                p.Id,
                p.Name,
                _db.Clients
                    .Where(c => c.Id == p.ClientId)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                p.ColorAccent,
                p.HourlyRate != null ? p.HourlyRate.Amount : (decimal?)null,
                p.Tasks
                    .Where(t => !t.IsDeleted)
                    .OrderBy(t => t.Name)
                    .Select(t => new TaskOptionDto(t.Id, t.Name, t.IsBillable))
                    .ToList()))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return list.AsReadOnly();
    }

    public Task<ProjectOptionDto?> GetByIdAsync(Guid projectId, Guid userId, CancellationToken ct) =>
        _db.Projects
            .Where(p => p.Id == projectId && p.UserId == userId && !p.IsDeleted)
            .Select(p => new ProjectOptionDto(
                p.Id,
                p.Name,
                _db.Clients
                    .Where(c => c.Id == p.ClientId)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                p.ColorAccent,
                p.HourlyRate != null ? p.HourlyRate.Amount : (decimal?)null,
                p.Tasks
                    .Where(t => !t.IsDeleted)
                    .OrderBy(t => t.Name)
                    .Select(t => new TaskOptionDto(t.Id, t.Name, t.IsBillable))
                    .ToList()))
            .FirstOrDefaultAsync(ct);
}
