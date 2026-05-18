namespace TrackFlow.Infrastructure.Queries;

public interface IClientListItemsQuery
{
    Task<int> CountAsync(Guid userId, CancellationToken ct);
}
