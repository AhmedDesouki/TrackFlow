using FluentValidation;
using TrackFlow.Application.Auth.Dtos;

namespace TrackFlow.Application.Auth.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(10)
            .Matches(@"\d").WithMessage("Password must contain at least one digit.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.");
    }
}
