using FluentValidation;

namespace TrackFlow.Application.Projects.Validators;

public sealed class UpdateProjectRequestValidator : AbstractValidator<UpdateProjectRequest>
{
    private static readonly string[] AllowedColors = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public UpdateProjectRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(200).When(r => r.Name is not null);
        RuleFor(r => r.Color).Must(c => AllowedColors.Contains(c))
            .WithMessage("Color must be one of: violet, amber, emerald, sky, rose, slate.")
            .When(r => r.Color is not null);
        RuleFor(r => r.DefaultHourlyRate).GreaterThanOrEqualTo(0).When(r => r.DefaultHourlyRate.HasValue);
    }
}
