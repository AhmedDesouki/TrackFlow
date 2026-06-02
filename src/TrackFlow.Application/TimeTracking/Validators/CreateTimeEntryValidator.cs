using FluentValidation;

namespace TrackFlow.Application.TimeTracking.Validators;

public sealed class CreateTimeEntryValidator : AbstractValidator<CreateTimeEntryRequest>
{
    public CreateTimeEntryValidator()
    {
        RuleFor(r => r.EndedAt)
            .GreaterThan(r => r.StartedAt)
            .WithMessage("EndedAt must be after StartedAt.");

        RuleFor(r => r.Description)
            .MaximumLength(2000)
            .When(r => r.Description is not null);

        RuleFor(r => r.HourlyRate)
            .GreaterThanOrEqualTo(0)
            .When(r => r.HourlyRate.HasValue)
            .WithMessage("Hourly rate must be non-negative.");
    }
}
