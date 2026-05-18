using TrackFlow.Application.Preferences.DTOs;

namespace TrackFlow.Application.Preferences;

public interface IUserPreferencesService
{
    Task<UserPreferencesDto> GetForUser(Guid userId, CancellationToken ct);
    Task<UserPreferencesDto> Update(Guid userId, UpdateUserPreferencesRequest req, CancellationToken ct);
}
