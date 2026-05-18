namespace TrackFlow.Application.Clients;

public interface IClientService
{
    Task EnsureOwnerAsync(Guid clientId, Guid userId, CancellationToken ct);
}
