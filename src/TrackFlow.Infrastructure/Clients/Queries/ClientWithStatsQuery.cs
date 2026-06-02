using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Clients.DTOs;
using TrackFlow.Domain.Projects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Clients.Queries;

public sealed class ClientWithStatsQuery : IClientWithStatsQuery
{
    private readonly TrackFlowDbContext _db;

    public ClientWithStatsQuery(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<ClientWithStatsDto?> Run(Guid userId, Guid clientId, CancellationToken ct)
    {
        var clientData = await _db.Clients
            .Where(c => c.Id == clientId && c.UserId == userId && !c.IsDeleted)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Industry,
                c.Email,
                c.Phone,
                c.Website,
                c.Notes,
                c.AvatarColor,
                CreatedAt = c.Timestamps.CreatedAt,
                ActiveCount = _db.Projects.Count(p => p.ClientId == c.Id && !p.IsDeleted && p.Status == ProjectStatus.Active),
                OnHoldCount = _db.Projects.Count(p => p.ClientId == c.Id && !p.IsDeleted && p.Status == ProjectStatus.OnHold),
                CompletedCount = _db.Projects.Count(p => p.ClientId == c.Id && !p.IsDeleted && p.Status == ProjectStatus.Completed),
                ArchivedCount = _db.Projects.Count(p => p.ClientId == c.Id && !p.IsDeleted && p.Status == ProjectStatus.Archived),
            })
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        if (clientData is null) return null;

        var timeAgg = await _db.TimeEntries
            .Where(t => !t.IsDeleted && t.ProjectId != null &&
                        _db.Projects.Any(p => p.Id == t.ProjectId && p.ClientId == clientId && !p.IsDeleted))
            .Select(t => new
            {
                Hours = EF.Functions.DateDiffSecond(t.Range.StartedAt, t.Range.EndedAt),
                Amount = t.IsBillable && t.Earnings != null ? (decimal?)t.Earnings.Amount : null,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return new ClientWithStatsDto
        {
            Id = clientData.Id,
            Name = clientData.Name,
            Industry = clientData.Industry,
            Email = clientData.Email,
            Phone = clientData.Phone,
            Website = clientData.Website,
            Notes = clientData.Notes,
            AvatarColor = clientData.AvatarColor,
            CreatedAt = clientData.CreatedAt,
            Stats = new ClientStatsDto
            {
                ProjectCountByStatus = new ProjectCountByStatusDto
                {
                    Active = clientData.ActiveCount,
                    OnHold = clientData.OnHoldCount,
                    Completed = clientData.CompletedCount,
                    Archived = clientData.ArchivedCount,
                },
                TotalHours = Math.Round(
                    timeAgg.Count > 0 ? timeAgg.Sum(x => (decimal)x.Hours / 3600m) : 0m,
                    2, MidpointRounding.ToEven),
                TotalAmount = Math.Round(
                    timeAgg.Any(x => x.Amount.HasValue)
                        ? timeAgg.Where(x => x.Amount.HasValue).Sum(x => x.Amount!.Value)
                        : 0m,
                    2, MidpointRounding.ToEven),
            },
        };
    }
}
