using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Clients.DTOs;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Clients.Queries;

public sealed class ClientTimeSummaryQuery : IClientTimeSummaryQuery
{
    private readonly TrackFlowDbContext _db;

    public ClientTimeSummaryQuery(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<ClientTimeSummaryDto?> Run(Guid userId, Guid clientId, CancellationToken ct)
    {
        var clientExists = await _db.Clients
            .AnyAsync(c => c.Id == clientId && c.UserId == userId && !c.IsDeleted, ct)
            .ConfigureAwait(false);

        if (!clientExists) return null;

        var rows = await (
            from t in _db.TimeEntries
            join p in _db.Projects on t.ProjectId equals p.Id
            where !t.IsDeleted && p.ClientId == clientId && !p.IsDeleted && p.UserId == userId
            select new
            {
                ProjectId = p.Id,
                ProjectName = p.Name,
                DurationSec = EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt),
                t.IsBillable,
                EarningsAmount = t.IsBillable && t.Earnings != null ? (decimal?)t.Earnings.Amount : null,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var perProject = rows
            .GroupBy(r => new { r.ProjectId, r.ProjectName })
            .Select(g => new ProjectTimeSummaryEntryDto(
                ProjectId: g.Key.ProjectId,
                ProjectName: g.Key.ProjectName,
                Hours: (double)g.Sum(r => (decimal)r.DurationSec / 3600m),
                Amount: (double)g.Where(r => r.EarningsAmount.HasValue).Sum(r => r.EarningsAmount!.Value),
                BillableHours: (double)g.Where(r => r.IsBillable).Sum(r => (decimal)r.DurationSec / 3600m),
                NonBillableHours: (double)g.Where(r => !r.IsBillable).Sum(r => (decimal)r.DurationSec / 3600m)))
            .ToList();

        return new ClientTimeSummaryDto(
            TotalHours: perProject.Sum(p => p.Hours),
            BillableHours: perProject.Sum(p => p.BillableHours),
            NonBillableHours: perProject.Sum(p => p.NonBillableHours),
            TotalAmount: perProject.Sum(p => p.Amount),
            ByProject: perProject);
    }
}
