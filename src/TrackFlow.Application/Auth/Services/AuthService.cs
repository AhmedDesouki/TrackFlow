using FluentValidation;
using TrackFlow.Application.Auth.Dtos;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Auth.Services;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityService _identity;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IClock _clock;

    public AuthService(
        IIdentityService identity,
        IJwtTokenGenerator jwt,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IClock clock)
    {
        _identity = identity;
        _jwt = jwt;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _clock = clock;
    }

    public async Task<AuthOutcome> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = await _registerValidator.ValidateAsync(request, ct).ConfigureAwait(false);
        if (!validation.IsValid)
            return new AuthOutcome(false, null, validation.Errors.Select(e => e.ErrorMessage).ToArray());

        var result = await _identity.CreateUserAsync(request.Email, request.Password, ct).ConfigureAwait(false);
        if (!result.Succeeded)
            return new AuthOutcome(false, null, result.Errors);

        var (token, expiresAt) = _jwt.Generate(result.UserId!.Value, result.Email!);
        var response = new AuthResponse(token, "Bearer", expiresAt, result.UserId.Value, result.Email!);
        return new AuthOutcome(true, response, Array.Empty<string>());
    }

    public async Task<AuthOutcome> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = await _loginValidator.ValidateAsync(request, ct).ConfigureAwait(false);
        if (!validation.IsValid)
            return new AuthOutcome(false, null, ["Invalid credentials"]);

        var result = await _identity.ValidateCredentialsAsync(request.Email, request.Password, ct).ConfigureAwait(false);
        if (!result.Succeeded)
            return new AuthOutcome(false, null, ["Invalid credentials"]);

        var (token, expiresAt) = _jwt.Generate(result.UserId!.Value, result.Email!);
        var response = new AuthResponse(token, "Bearer", expiresAt, result.UserId.Value, result.Email!);
        return new AuthOutcome(true, response, Array.Empty<string>());
    }
}
