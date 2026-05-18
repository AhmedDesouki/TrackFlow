using TrackFlow.Domain.Preferences;

namespace TrackFlow.Domain.Abstractions;

public interface IUserPreferencesRepository
{
    Task<UserPreferences?> GetByUserId(Guid userId, CancellationToken ct);
    Task Add(UserPreferences prefs, CancellationToken ct);
    Task SaveChanges(CancellationToken ct);
}
