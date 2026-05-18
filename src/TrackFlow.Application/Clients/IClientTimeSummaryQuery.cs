namespace TrackFlow.Application.Clients;

public interface IClientTimeSummaryQuery
{
    Task<bool> HasDataAsync(Guid clientId, Guid userId, CancellationToken ct);
}
