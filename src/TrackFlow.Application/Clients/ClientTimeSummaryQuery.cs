using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients;

// Stub kept for testing; real implementation is in Infrastructure
public sealed class StubClientTimeSummaryQuery : IClientTimeSummaryQuery
{
    public Task<ClientTimeSummaryDto?> Run(Guid userId, Guid clientId, CancellationToken ct) =>
        Task.FromResult<ClientTimeSummaryDto?>(null);
}
