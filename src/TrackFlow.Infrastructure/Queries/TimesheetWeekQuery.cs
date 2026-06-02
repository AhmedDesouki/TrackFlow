using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Queries;

public sealed class TimesheetWeekQuery(TrackFlowDbContext db) : ITimesheetWeekQuery
{
    private static readonly IReadOnlyList<string> DayNames = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public async Task<TimesheetWeekDto> ReadAsync(
        Guid userId, DateOnly weekStarting, TimeZoneInfo tz, CancellationToken ct)
    {
        var localMidnight = weekStarting.ToDateTime(TimeOnly.MinValue);
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz);
        var toUtc = fromUtc.AddDays(7);

        var entries = await (
            from e in db.TimeEntries
            where e.UserId == userId && !e.IsDeleted
                  && e.Range.StartedAt >= fromUtc && e.Range.StartedAt < toUtc
                  && e.ProjectId != null
            join p in db.Projects on e.ProjectId equals p.Id into ps
            from p in ps.DefaultIfEmpty()
            join pt in db.ProjectTasks on e.ProjectTaskId equals pt.Id into pts
            from pt in pts.DefaultIfEmpty()
            select new
            {
                e.ProjectId,
                e.ProjectTaskId,
                e.IsBillable,
                StartedAt = e.Range.StartedAt,
                DurationSeconds = (long)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt),
                ProjectName = p != null ? p.Name : null,
                ProjectColor = p != null ? p.ColorAccent : null,
                TaskName = pt != null ? pt.Name : null,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Pre-compute the 7 UTC day boundaries
        var dayStarts = Enumerable.Range(0, 7)
            .Select(i => fromUtc.AddDays(i))
            .ToArray();

        var rows = entries
            .GroupBy(e => (e.ProjectId, e.ProjectTaskId))
            .Select(g =>
            {
                var first = g.First();

                // Skip rows whose project can't be resolved (orphaned entries)
                if (first.ProjectId is null || first.ProjectName is null)
                    return null;

                var project = new ProjectRefDto(
                    first.ProjectId.Value,
                    first.ProjectName,
                    first.ProjectColor ?? string.Empty);

                var task = first.ProjectTaskId.HasValue && first.TaskName is not null
                    ? new TaskRefDto(first.ProjectTaskId.Value, first.TaskName)
                    : null;

                var hours = dayStarts
                    .Select((dayStart, i) =>
                    {
                        var dayEnd = i < 6 ? dayStarts[i + 1] : toUtc;
                        return g
                            .Where(e => e.StartedAt >= dayStart && e.StartedAt < dayEnd)
                            .Sum(e => (decimal)e.DurationSeconds) / 3600m;
                    })
                    .ToArray<decimal>();

                return new TimesheetRowDto(project, task, hours, first.IsBillable);
            })
            .Where(r => r is not null)
            .ToList();

        return new TimesheetWeekDto(weekStarting, DayNames, rows!);
    }
}
