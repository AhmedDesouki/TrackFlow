using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Projects;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Projects.Queries;

public sealed class ClientProjectsQuery : IClientProjectsQuery
{
    private readonly TrackFlowDbContext _db;
    private readonly IClock _clock;

    public ClientProjectsQuery(TrackFlowDbContext db, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(clock);
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProjectDto>> Run(Guid userId, Guid clientId, bool showArchived, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        var source = _db.Projects.Where(p => p.ClientId == clientId && p.UserId == userId && !p.IsDeleted);
        return await MaterializeProjectDtos(source, showArchived, today, ct).ConfigureAwait(false);
    }

    public async Task<ProjectDto?> GetSingle(Guid userId, Guid projectId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        var source = _db.Projects.Where(p => p.Id == projectId && p.UserId == userId && !p.IsDeleted);
        var results = await MaterializeProjectDtos(source, showArchived: true, today, ct).ConfigureAwait(false);
        return results.Count == 0 ? null : results[0];
    }

    private async Task<IReadOnlyList<ProjectDto>> MaterializeProjectDtos(
        IQueryable<Project> source,
        bool showArchived,
        DateOnly today,
        CancellationToken ct)
    {
        var filtered = showArchived
            ? source
            : source.Where(p => p.Status == ProjectStatus.Active || p.Status == ProjectStatus.OnHold);

        var rows = await filtered
            .OrderBy(p => p.Status == ProjectStatus.Active ? 0
                : p.Status == ProjectStatus.OnHold ? 1
                : p.Status == ProjectStatus.Completed ? 2 : 3)
            .ThenBy(p => p.Deadline)
            .Select(p => new
            {
                p.Id,
                p.ClientId,
                p.Name,
                p.Description,
                p.Status,
                BudgetType = p.Budget.Type,
                BudgetAmount = p.Budget.Amount,
                HourlyRateAmount = (decimal?)p.HourlyRate!.Amount,
                p.StartDate,
                p.Deadline,
                p.TeamMembers,
                p.ColorAccent,
                LoggedHours = (decimal?)_db.TimeEntries
                    .Where(t => t.ProjectId == p.Id && !t.IsDeleted)
                    .Sum(t => (decimal?)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m),
                LoggedAmount = (decimal?)_db.TimeEntries
                    .Where(t => t.ProjectId == p.Id && !t.IsDeleted && t.IsBillable && t.Earnings != null)
                    .Sum(t => (decimal?)t.Earnings!.Amount),
                BillableHours = (decimal?)_db.TimeEntries
                    .Where(t => t.ProjectId == p.Id && !t.IsDeleted && t.IsBillable)
                    .Sum(t => (decimal?)EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt) / 3600m),
                Tasks = p.Tasks
                    .Where(tk => !tk.IsDeleted)
                    .Select(tk => new
                    {
                        tk.Id,
                        ProjectId = p.Id,
                        tk.Name,
                        tk.Type,
                        tk.Status,
                        tk.IsBillable,
                        tk.Assignee,
                        tk.EstimatedHours,
                        tk.DueDate,
                        TaskLoggedHours = (decimal?)_db.TimeEntries
                            .Where(te => te.ProjectTaskId == tk.Id && !te.IsDeleted)
                            .Sum(te => (decimal?)EF.Functions.DateDiffSecond(te.Range.StartedAt, te.Range.EndedAt) / 3600m),
                    })
                    .ToList(),
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Round derived hour/money/percent values to 2dp with banker's rounding so the
        // wire format is clean and aggregations stay bias-free. IsOverBudget compares
        // against the unrounded burnPercent to keep the boundary at exactly 100%.
        static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.ToEven);

        return rows.Select(row =>
        {
            var loggedHours = row.LoggedHours ?? 0m;
            var loggedAmount = row.LoggedAmount ?? 0m;
            var billableHours = row.BillableHours ?? 0m;
            var budgetAmount = row.BudgetAmount;

            var burnPercent = row.BudgetType == BudgetType.Time
                ? (budgetAmount > 0m ? loggedHours / budgetAmount * 100m : 0m)
                : (budgetAmount > 0m ? loggedAmount / budgetAmount * 100m : 0m);

            return new ProjectDto
            {
                Id = row.Id,
                ClientId = row.ClientId,
                Name = row.Name,
                Description = row.Description,
                Status = ProjectStatusWire.ToWire(row.Status),
                Budget = new BudgetDto
                {
                    Type = BudgetTypeWire.ToWire(row.BudgetType),
                    Amount = row.BudgetAmount,
                },
                HourlyRate = Round2(row.HourlyRateAmount ?? 0m),
                LoggedHours = Round2(loggedHours),
                LoggedAmount = Round2(loggedAmount),
                BillableHours = Round2(billableHours),
                StartDate = row.StartDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                Deadline = row.Deadline.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                TeamMembers = row.TeamMembers,
                ColorAccent = row.ColorAccent,
                Tasks = row.Tasks.Select(tk => new TaskDto
                {
                    Id = tk.Id,
                    ProjectId = tk.ProjectId,
                    Name = tk.Name,
                    Type = TaskTypeWire.ToWire(tk.Type),
                    Status = TaskStatusWire.ToWire(tk.Status),
                    Billable = tk.IsBillable,
                    Assignee = tk.Assignee,
                    EstimatedHours = tk.EstimatedHours.HasValue ? Round2(tk.EstimatedHours.Value) : null,
                    LoggedHours = Round2(tk.TaskLoggedHours ?? 0m),
                    DueDate = tk.DueDate.HasValue ? tk.DueDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : null,
                }).ToList(),
                Health = new HealthIndicatorsDto
                {
                    BurnPercent = Round2(burnPercent),
                    IsOverBudget = burnPercent >= 100m,
                    DaysUntilDeadline = row.Deadline.DayNumber - today.DayNumber,
                },
            };
        }).ToList().AsReadOnly();
    }
}
