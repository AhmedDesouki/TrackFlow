using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Preferences;

public sealed class UserPreferencesService : IUserPreferencesService
{
    private readonly IUserPreferencesRepository _repo;

    public UserPreferencesService(IUserPreferencesRepository repo)
    {
        ArgumentNullException.ThrowIfNull(repo);
        _repo = repo;
    }

    public Task EnsureCreatedAsync(Guid userId, CancellationToken ct) =>
        Task.CompletedTask;
}
