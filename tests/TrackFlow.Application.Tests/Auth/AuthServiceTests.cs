using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using TrackFlow.Application.Auth.Dtos;
using TrackFlow.Application.Auth.Services;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Application.Tests.Auth;

public sealed class AuthServiceTests
{
    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();
    private readonly Mock<IValidator<RegisterRequest>> _registerValidatorMock = new();
    private readonly Mock<IValidator<LoginRequest>> _loginValidatorMock = new();
    private readonly Mock<IClock> _clockMock = new();

    private AuthService CreateSut() => new(
        _identityMock.Object,
        _jwtMock.Object,
        _registerValidatorMock.Object,
        _loginValidatorMock.Object,
        _clockMock.Object);

    [Fact]
    public async Task RegisterAsync_WithValidRequest_ReturnsAuthResponse()
    {
        var userId = Guid.NewGuid();
        const string email = "alice@example.com";
        const string token = "test.jwt.token";
        var expiresAt = DateTimeOffset.UtcNow.AddHours(8);

        _registerValidatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<RegisterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _identityMock
            .Setup(i => i.CreateUserAsync(email, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityOperationResult.Success(userId, email));

        _jwtMock
            .Setup(j => j.Generate(userId, email))
            .Returns((token, expiresAt));

        var sut = CreateSut();
        var outcome = await sut.RegisterAsync(new RegisterRequest(email, "Password123!"), CancellationToken.None);

        outcome.Succeeded.Should().BeTrue();
        outcome.Response.Should().NotBeNull();
        outcome.Response!.AccessToken.Should().Be(token);
        outcome.Response.UserId.Should().Be(userId);
        outcome.Response.Email.Should().Be(email);
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidEmail_ReturnsFailureWithoutCallingIdentity()
    {
        _registerValidatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<RegisterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[] { new ValidationFailure("Email", "Invalid email") }));

        var sut = CreateSut();
        var outcome = await sut.RegisterAsync(new RegisterRequest("bad-email", "Password123!"), CancellationToken.None);

        outcome.Succeeded.Should().BeFalse();
        _identityMock.Verify(i => i.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WhenIdentityFails_ReturnsGenericErrorWithoutLeak()
    {
        _loginValidatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _identityMock
            .Setup(i => i.ValidateCredentialsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityOperationResult.Failure("User not found"));

        var sut = CreateSut();
        var outcome = await sut.LoginAsync(new LoginRequest("alice@example.com", "wrongpassword"), CancellationToken.None);

        outcome.Succeeded.Should().BeFalse();
        outcome.Errors.Should().ContainSingle().Which.Should().Be("Invalid credentials");
    }
}
