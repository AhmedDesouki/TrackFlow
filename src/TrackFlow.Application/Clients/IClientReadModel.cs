namespace TrackFlow.Application.Clients;

public interface IClientReadModel
{
    Task<bool> ExistsAsync(Guid clientId, Guid userId, CancellationToken ct);
}
