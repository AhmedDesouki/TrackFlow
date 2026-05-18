namespace TrackFlow.Application.Clients;

public sealed class ClientTimeSummaryQuery : IClientTimeSummaryQuery
{
    public Task<bool> HasDataAsync(Guid clientId, Guid userId, CancellationToken ct) =>
        Task.FromResult(false);
}
