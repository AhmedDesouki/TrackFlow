using TrackFlow.Application.Auth.Dtos;

namespace TrackFlow.Application.Auth.Services;

public interface IAuthService
{
    Task<AuthOutcome> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthOutcome> LoginAsync(LoginRequest request, CancellationToken ct);
}

public sealed record AuthOutcome(bool Succeeded, AuthResponse? Response, IReadOnlyList<string> Errors);
