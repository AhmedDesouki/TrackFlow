using FluentValidation;

namespace TrackFlow.Application.Projects.Validators;

public sealed class CreateProjectRequestValidator : AbstractValidator<CreateProjectRequest>
{
    private static readonly string[] AllowedColors = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public CreateProjectRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(200);
        RuleFor(r => r.Color).Must(c => AllowedColors.Contains(c))
            .WithMessage("Color must be one of: violet, amber, emerald, sky, rose, slate.");
        RuleFor(r => r.DefaultHourlyRate).GreaterThanOrEqualTo(0).When(r => r.DefaultHourlyRate.HasValue);
    }
}
