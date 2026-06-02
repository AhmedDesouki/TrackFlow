using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class TimeEntryProjection(TrackFlowDbContext db) : ITimeEntryProjection
{
    public async Task<IReadOnlyList<TimeEntryDto>> ListInUtcWindowAsync(
        Guid userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken ct)
    {
        var list = await (
            from e in db.TimeEntries
            where e.UserId == userId
                  && !e.IsDeleted
                  && e.Range.StartedAt >= fromUtc
                  && e.Range.StartedAt < toUtc
            orderby e.Range.StartedAt descending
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
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return list;
    }

    public Task<TimeEntryDto?> GetEntryDtoAsync(Guid entryId, Guid userId, CancellationToken ct) =>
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
