namespace TrackFlow.Application.Preferences;

public interface IUserPreferencesService
{
    Task EnsureCreatedAsync(Guid userId, CancellationToken ct);
}
