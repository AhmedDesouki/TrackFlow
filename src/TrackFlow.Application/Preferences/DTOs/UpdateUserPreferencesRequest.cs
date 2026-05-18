namespace TrackFlow.Application.Preferences.DTOs;

public sealed record UpdateUserPreferencesRequest
{
    public Guid? LastSelectedClientId { get; init; }
}
