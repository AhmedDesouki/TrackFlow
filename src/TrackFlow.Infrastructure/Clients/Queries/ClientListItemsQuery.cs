using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Clients;
using TrackFlow.Application.Clients.DTOs;
using TrackFlow.Domain.Projects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Clients.Queries;

public sealed class ClientListItemsQuery : IClientListItemsQuery
{
    private readonly TrackFlowDbContext _db;

    public ClientListItemsQuery(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<ClientListItemDto>> Run(Guid userId, string? search, CancellationToken ct)
    {
        var query = _db.Clients.Where(c => c.UserId == userId && !c.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c =>
                c.Name.StartsWith(search) ||
                c.Industry.Contains(search));
        }

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new ClientListItemDto
            {
                Id = c.Id,
                Name = c.Name,
                Industry = c.Industry,
                AvatarColor = c.AvatarColor,
                ActiveProjectCount = _db.Projects
                    .Count(p => p.ClientId == c.Id && !p.IsDeleted && p.Status == ProjectStatus.Active),
                TotalProjectCount = _db.Projects
                    .Count(p => p.ClientId == c.Id && !p.IsDeleted),
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }
}
