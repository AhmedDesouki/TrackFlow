using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Dashboard.Queries;

public sealed class ActiveTimerForDashboardProjection(TrackFlowDbContext db)
    : IActiveTimerForDashboardProjection
{
    public Task<DashboardActiveTimerDto?> ExecuteAsync(Guid userId, IClock clock, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var now = clock.UtcNow;
        return db.ActiveTimers
            .Where(t => t.UserId == userId && t.IsActive)
            .Select(t => new DashboardActiveTimerDto(
                t.Id,
                t.ProjectId,
                t.ProjectId == null
                    ? null
                    : db.Projects
                        .Where(p => p.Id == t.ProjectId && !p.IsDeleted)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                t.ProjectId == null
                    ? null
                    : db.Projects
                        .Where(p => p.Id == t.ProjectId && !p.IsDeleted)
                        .Join(db.Clients.Where(c => !c.IsDeleted),
                              p => p.ClientId, c => c.Id, (p, c) => c.Name)
                        .FirstOrDefault(),
                t.Description,
                t.StartedAt,
                (long)EF.Functions.DateDiffSecond(t.StartedAt, now),
                t.IsBillable,
                t.HourlyRate == null ? 0m : t.HourlyRate.Amount))
            .FirstOrDefaultAsync(ct);
    }
}
