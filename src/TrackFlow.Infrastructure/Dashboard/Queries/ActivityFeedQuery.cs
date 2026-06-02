using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Dashboard.Queries;

public sealed class ActivityFeedQuery(TrackFlowDbContext db, ITimerEventRepository timerEvents)
    : IActivityFeedQuery
{
    public async Task<IReadOnlyList<ActivityEventDto>> ExecuteAsync(
        Guid userId, string ianaTz, IClock clock, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(clock);

        var lookbackUtc = clock.UtcNow.AddDays(-30);

        // Source 1 — TimerEvents
        var timerEntities = await timerEvents.ListRecentAsync(userId, lookbackUtc, top: 20, ct)
            .ConfigureAwait(false);

        var projectIds = timerEntities
            .Where(e => e.ProjectId != null)
            .Select(e => e.ProjectId!.Value)
            .Distinct()
            .ToList();

        var nameLookup = await db.Projects
            .Where(p => projectIds.Contains(p.Id) && !p.IsDeleted)
            .Select(p => new
            {
                p.Id,
                p.Name,
                ClientName = db.Clients
                    .Where(c => c.Id == p.ClientId && !c.IsDeleted)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
            })
            .ToDictionaryAsync(x => x.Id, ct)
            .ConfigureAwait(false);

        var timerDtos = timerEntities.Select(e =>
        {
            var projectName = e.ProjectId.HasValue && nameLookup.TryGetValue(e.ProjectId.Value, out var proj)
                ? proj.Name : null;
            var clientName = e.ProjectId.HasValue && nameLookup.TryGetValue(e.ProjectId.Value, out var proj2)
                ? proj2.ClientName : null;
            return new ActivityEventDto(
                $"tev-{e.Id}",
                e.Kind.ToWire(),
                e.OccurredAt,
                e.Kind == TimerEventKind.Start ? "Timer started" : "Timer stopped",
                e.Description,
                projectName,
                clientName,
                null,
                e.Kind == TimerEventKind.Start ? e.IsBillable : null,
                null);
        }).ToList();

        // Source 2 — TimeEntries
        var entryDtos = await db.TimeEntries
            .Where(e => e.UserId == userId && !e.IsDeleted && e.Range.EndedAt >= lookbackUtc)
            .OrderByDescending(e => e.Range.EndedAt)
            .Take(20)
            .Select(e => new ActivityEventDto(
                "te-" + e.Id.ToString(),
                "time-entry",
                e.Range.EndedAt,
                "Time logged",
                e.Description,
                e.ProjectId == null
                    ? null
                    : db.Projects.Where(p => p.Id == e.ProjectId && !p.IsDeleted).Select(p => p.Name).FirstOrDefault(),
                e.ProjectId == null
                    ? null
                    : db.Projects
                        .Where(p => p.Id == e.ProjectId && !p.IsDeleted)
                        .Join(db.Clients.Where(c => !c.IsDeleted), p => p.ClientId, c => c.Id, (p, c) => c.Name)
                        .FirstOrDefault(),
                (long?)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt),
                (bool?)e.IsBillable,
                null))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Source 3 — Synthetic project-status events
        var statusDtos = await BuildProjectStatusEventsAsync(userId, clock, ct).ConfigureAwait(false);

        return timerDtos
            .Concat(entryDtos)
            .Concat(statusDtos)
            .OrderByDescending(e => e.Timestamp)
            .ThenBy(e => EventTypePriority(e.Type))
            .ThenBy(e => e.Id)
            .Take(20)
            .ToList();
    }

    private async Task<IReadOnlyList<ActivityEventDto>> BuildProjectStatusEventsAsync(
        Guid userId, IClock clock, CancellationToken ct)
    {
        var now = clock.UtcNow;

        var rows = await db.Projects
            .Where(p => p.UserId == userId && !p.IsDeleted
                        && (p.Status == ProjectStatus.Active || p.Status == ProjectStatus.OnHold))
            .Select(p => new
            {
                p.Id,
                p.Name,
                ClientName = db.Clients
                    .Where(c => c.Id == p.ClientId && !c.IsDeleted)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                BudgetType = p.Budget.Type,
                BudgetAmount = p.Budget.Amount,
                p.Deadline,
                LoggedSeconds = (long?)db.TimeEntries
                    .Where(e => e.ProjectId == p.Id && !e.IsDeleted)
                    .Sum(e => (long?)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt)) ?? 0L,
                LoggedAmount = (decimal?)db.TimeEntries
                    .Where(e => e.ProjectId == p.Id && !e.IsDeleted && e.IsBillable && e.Earnings != null)
                    .Sum(e => (decimal?)e.Earnings!.Amount) ?? 0m,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var events = new List<ActivityEventDto>();

        foreach (var r in rows)
        {
            var loggedHours = r.LoggedSeconds / 3600m;
            var burnPercent = r.BudgetType == BudgetType.Money
                ? (r.BudgetAmount == 0 ? 0m : r.LoggedAmount / r.BudgetAmount * 100m)
                : (r.BudgetAmount == 0 ? 0m : loggedHours / r.BudgetAmount * 100m);
            var isOverBudget = burnPercent >= 100m;
            var daysUntil = r.Deadline.DayNumber - today.DayNumber;

            if (isOverBudget)
            {
                events.Add(new ActivityEventDto(
                    $"ps-{r.Id}-budget",
                    "project-status",
                    now,
                    "Over budget",
                    $"{r.Name} has exceeded its budget ({burnPercent:F0}% used).",
                    r.Name,
                    r.ClientName,
                    null, null,
                    "warning"));
            }
            else if (burnPercent >= 75m)
            {
                events.Add(new ActivityEventDto(
                    $"ps-{r.Id}-budget",
                    "project-status",
                    now,
                    "Budget warning",
                    $"{r.Name} is at {burnPercent:F0}% of budget.",
                    r.Name,
                    r.ClientName,
                    null, null,
                    "warning"));
            }

            if (daysUntil < 0)
            {
                events.Add(new ActivityEventDto(
                    $"ps-{r.Id}-deadline",
                    "project-status",
                    now,
                    "Overdue",
                    $"{r.Name} deadline was {Math.Abs(daysUntil)} day(s) ago.",
                    r.Name,
                    r.ClientName,
                    null, null,
                    "warning"));
            }
            else if (daysUntil <= 7)
            {
                events.Add(new ActivityEventDto(
                    $"ps-{r.Id}-deadline",
                    "project-status",
                    now,
                    "Deadline approaching",
                    $"{r.Name} is due in {daysUntil} day(s).",
                    r.Name,
                    r.ClientName,
                    null, null,
                    "warning"));
            }
        }

        return events;
    }

    private static int EventTypePriority(string type) => type switch
    {
        "project-status" => 0,
        "timer-start"    => 1,
        "timer-stop"     => 2,
        "time-entry"     => 3,
        _                => 4,
    };
}
