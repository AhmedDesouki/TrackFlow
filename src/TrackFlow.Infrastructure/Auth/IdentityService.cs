using Microsoft.AspNetCore.Identity;
using TrackFlow.Application.Auth.Services;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Auth;

public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IClock _clock;

    public IdentityService(UserManager<ApplicationUser> userManager, IClock clock)
    {
        _userManager = userManager;
        _clock = clock;
    }

    public async Task<IdentityOperationResult> CreateUserAsync(string email, string password, CancellationToken ct)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            CreatedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow,
            IsDeleted = false,
        };

        var result = await _userManager.CreateAsync(user, password).ConfigureAwait(false);

        return result.Succeeded
            ? IdentityOperationResult.Success(user.Id, user.Email!)
            : IdentityOperationResult.Failure(result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<IdentityOperationResult> ValidateCredentialsAsync(string email, string password, CancellationToken ct)
    {
        var user = await _userManager.FindByEmailAsync(email).ConfigureAwait(false);
        if (user is null || user.IsDeleted)
            return IdentityOperationResult.Failure("Invalid credentials");

        var ok = await _userManager.CheckPasswordAsync(user, password).ConfigureAwait(false);
        return ok
            ? IdentityOperationResult.Success(user.Id, user.Email!)
            : IdentityOperationResult.Failure("Invalid credentials");
    }

    public async Task<(Guid UserId, string Email)?> GetUserByEmailAsync(string email, CancellationToken ct)
    {
        var user = await _userManager.FindByEmailAsync(email).ConfigureAwait(false);
        if (user is null || user.IsDeleted)
            return null;
        return (user.Id, user.Email!);
    }
}
