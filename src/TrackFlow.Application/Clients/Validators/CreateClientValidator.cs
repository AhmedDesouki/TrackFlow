using FluentValidation;
using TrackFlow.Application.Clients.DTOs;

namespace TrackFlow.Application.Clients.Validators;

public sealed class CreateClientValidator : AbstractValidator<CreateClientRequest>
{
    private static readonly string[] ColorAccents = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public CreateClientValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .Length(1, 120);

        RuleFor(x => x.Industry)
            .NotEmpty()
            .Length(1, 60);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(254);

        When(x => x.Phone != null, () =>
            RuleFor(x => x.Phone!).MaximumLength(40));

        When(x => x.Website != null, () =>
            RuleFor(x => x.Website!)
                .MaximumLength(400)
                .Must(v => Uri.TryCreate(v, UriKind.Absolute, out _))
                .WithMessage("Website must be a valid absolute URL."));

        When(x => x.Notes != null, () =>
            RuleFor(x => x.Notes!).MaximumLength(2000));

        When(x => x.AvatarColor != null, () =>
            RuleFor(x => x.AvatarColor!)
                .Must(v => ColorAccents.Contains(v, StringComparer.Ordinal))
                .WithMessage($"AvatarColor must be one of: {string.Join(", ", ColorAccents)}."));
    }
}
