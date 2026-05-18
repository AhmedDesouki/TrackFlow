namespace TrackFlow.Application.Clients;

public sealed class ClientReadModel : IClientReadModel
{
    public Task<bool> ExistsAsync(Guid clientId, Guid userId, CancellationToken ct) =>
        Task.FromResult(false);
}
