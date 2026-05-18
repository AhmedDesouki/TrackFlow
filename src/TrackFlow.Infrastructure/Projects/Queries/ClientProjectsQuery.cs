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

        return rows.Select(row =>
        {
            var loggedHours = (double)(row.LoggedHours ?? 0m);
            var loggedAmount = (double)(row.LoggedAmount ?? 0m);
            var billableHours = (double)(row.BillableHours ?? 0m);
            var budgetAmount = (double)row.BudgetAmount;

            var burnPercent = row.BudgetType == BudgetType.Time
                ? (budgetAmount > 0 ? loggedHours / budgetAmount * 100.0 : 0.0)
                : (budgetAmount > 0 ? loggedAmount / budgetAmount * 100.0 : 0.0);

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
                HourlyRate = row.HourlyRateAmount.HasValue ? (double)row.HourlyRateAmount.Value : 0d,
                LoggedHours = loggedHours,
                LoggedAmount = loggedAmount,
                BillableHours = billableHours,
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
                    EstimatedHours = tk.EstimatedHours.HasValue ? (double?)tk.EstimatedHours : null,
                    LoggedHours = (double)(tk.TaskLoggedHours ?? 0m),
                    DueDate = tk.DueDate.HasValue ? tk.DueDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : null,
                }).ToList(),
                Health = new HealthIndicatorsDto
                {
                    BurnPercent = burnPercent,
                    IsOverBudget = burnPercent >= 100.0,
                    DaysUntilDeadline = row.Deadline.DayNumber - today.DayNumber,
                },
            };
        }).ToList().AsReadOnly();
    }
}
