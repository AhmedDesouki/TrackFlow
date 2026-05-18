using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class TimerProjection(TrackFlowDbContext db, IClock clock) : ITimerProjection
{
    public Task<ActiveTimerDto?> GetActiveTimerDtoAsync(Guid userId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        return (
            from t in db.ActiveTimers
            where t.UserId == userId && t.IsActive
            join p in db.Projects on t.ProjectId equals p.Id into ps
            from p in ps.DefaultIfEmpty()
            join pt in db.ProjectTasks on t.ProjectTaskId equals pt.Id into pts
            from pt in pts.DefaultIfEmpty()
            select new ActiveTimerDto(
                t.Id,
                true,
                t.StartedAt,
                (long)EF.Functions.DateDiffSecond(t.StartedAt, now),
                t.Description,
                p != null ? new ProjectRefDto(p.Id, p.Name, p.ColorAccent) : null,
                pt != null ? new TaskRefDto(pt.Id, pt.Name) : null,
                t.IsBillable,
                t.HourlyRate != null ? (decimal?)t.HourlyRate.Amount : null))
            .FirstOrDefaultAsync(ct);
    }

    public Task<TimeEntryDto?> GetTimeEntryDtoAsync(Guid entryId, Guid userId, CancellationToken ct) =>
        (from e in db.TimeEntries
         where e.Id == entryId && e.UserId == userId && !e.IsDeleted
         join p in db.Projects on e.ProjectId equals p.Id into ps
         from p in ps.DefaultIfEmpty()
         join pt in db.ProjectTasks on e.ProjectTaskId equals pt.Id into pts
         from pt in pts.DefaultIfEmpty()
         select new TimeEntryDto(
             e.Id,
             e.Range.StartedAt,
             e.Range.EndedAt,
             (long)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt),
             e.Description,
             p != null ? new ProjectRefDto(p.Id, p.Name, p.ColorAccent) : null,
             pt != null ? new TaskRefDto(pt.Id, pt.Name) : null,
             e.IsBillable,
             e.HourlyRate != null ? (decimal?)e.HourlyRate.Amount : null,
             e.Earnings != null ? (decimal?)e.Earnings.Amount : null))
        .FirstOrDefaultAsync(ct);
}
