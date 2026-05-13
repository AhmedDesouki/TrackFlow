namespace TrackFlow.Application.Auth.Services;

public interface IJwtTokenGenerator
{
    (string AccessToken, DateTimeOffset ExpiresAt) Generate(Guid userId, string email);
}
