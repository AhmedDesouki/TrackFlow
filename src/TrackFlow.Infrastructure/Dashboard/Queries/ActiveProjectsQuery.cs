using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Dashboard;
using TrackFlow.Application.Dashboard.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Dashboard.Queries;

public sealed class ActiveProjectsQuery(TrackFlowDbContext db) : IActiveProjectsQuery
{
    public async Task<IReadOnlyList<ActiveProjectDto>> ExecuteAsync(
        Guid userId, string ianaTz, IClock clock, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(clock);

        var todayLocal = LocalCalendar.TodayIn(ianaTz, clock.UtcNow);

        var rows = await db.Projects
            .Where(p => p.UserId == userId && !p.IsDeleted && p.Status == ProjectStatus.Active)
            .Select(p => new
            {
                p.Id,
                p.Name,
                ClientName = db.Clients
                    .Where(c => c.Id == p.ClientId && !c.IsDeleted)
                    .Select(c => c.Name)
                    .FirstOrDefault() ?? "",
                BudgetType = p.Budget.Type,
                BudgetAmount = p.Budget.Amount,
                HourlyRate = p.HourlyRate == null ? 0m : p.HourlyRate.Amount,
                LoggedSeconds = (long?)db.TimeEntries
                    .Where(e => e.ProjectId == p.Id && !e.IsDeleted)
                    .Sum(e => (long?)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt)) ?? 0L,
                BillableSeconds = (long?)db.TimeEntries
                    .Where(e => e.ProjectId == p.Id && !e.IsDeleted && e.IsBillable)
                    .Sum(e => (long?)EF.Functions.DateDiffSecond(e.Range.StartedAt, e.Range.EndedAt)) ?? 0L,
                LoggedAmount = (decimal?)db.TimeEntries
                    .Where(e => e.ProjectId == p.Id && !e.IsDeleted && e.IsBillable && e.Earnings != null)
                    .Sum(e => (decimal?)e.Earnings!.Amount) ?? 0m,
                p.Deadline,
                p.TeamMembers,
                p.ColorAccent,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var dtos = rows.Select(r =>
        {
            var loggedHours = r.LoggedSeconds / 3600m;
            var billableHours = r.BillableSeconds / 3600m;

            var burnPercent = r.BudgetType == BudgetType.Money
                ? (r.BudgetAmount == 0 ? 0m : r.LoggedAmount / r.BudgetAmount * 100m)
                : (r.BudgetAmount == 0 ? 0m : loggedHours / r.BudgetAmount * 100m);

            var isOverBudget = burnPercent >= 100m;
            var daysUntil = r.Deadline.DayNumber - todayLocal.DayNumber;

            return new ActiveProjectDto(
                r.Id,
                r.Name,
                r.ClientName,
                "active",
                new DashboardBudgetDto(BudgetTypeWire.ToWire(r.BudgetType), r.BudgetAmount),
                r.HourlyRate,
                loggedHours,
                r.LoggedAmount,
                billableHours,
                r.Deadline,
                r.TeamMembers,
                new ProjectHealthDto(burnPercent, isOverBudget, daysUntil),
                r.ColorAccent);
        });

        return dtos
            .OrderByDescending(d => d.Health.IsOverBudget && d.Health.DaysUntilDeadline < 0)
            .ThenByDescending(d => d.Health.IsOverBudget)
            .ThenByDescending(d => d.Health.DaysUntilDeadline < 0)
            .ThenByDescending(d => d.Health.BurnPercent)
            .ThenBy(d => d.Health.DaysUntilDeadline)
            .ToList();
    }
}
