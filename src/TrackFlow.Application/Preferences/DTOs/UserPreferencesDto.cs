namespace TrackFlow.Application.Preferences.DTOs;

public sealed record UserPreferencesDto
{
    public required Guid? LastSelectedClientId { get; init; }
}
