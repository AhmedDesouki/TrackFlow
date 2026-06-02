namespace TrackFlow.Application.Auth.Services;

public interface IIdentityService
{
    Task<IdentityOperationResult> CreateUserAsync(string email, string password, CancellationToken ct);
    Task<IdentityOperationResult> ValidateCredentialsAsync(string email, string password, CancellationToken ct);
    Task<(Guid UserId, string Email)?> GetUserByEmailAsync(string email, CancellationToken ct);
}

public sealed record IdentityOperationResult(bool Succeeded, Guid? UserId, string? Email, IReadOnlyList<string> Errors)
{
    public static IdentityOperationResult Success(Guid userId, string email)
        => new(true, userId, email, Array.Empty<string>());
    public static IdentityOperationResult Failure(params string[] errors)
        => new(false, null, null, errors);
}
