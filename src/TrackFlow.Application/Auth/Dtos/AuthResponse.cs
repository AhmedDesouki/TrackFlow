namespace TrackFlow.Application.Auth.Dtos;
public sealed record AuthResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    Guid UserId,
    string Email);
