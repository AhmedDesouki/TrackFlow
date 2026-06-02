using FluentValidation;

namespace TrackFlow.Application.Projects.Validators;

public sealed class UpdateTaskRequestValidator : AbstractValidator<DTOs.UpdateTaskRequest>
{
    private static readonly string[] AllowedStatuses = ["open", "in-progress", "done"];

    public UpdateTaskRequestValidator()
    {
        When(x => x.Name != null, () =>
            RuleFor(x => x.Name!).NotEmpty().Length(1, 120));
        When(x => x.Status != null, () =>
            RuleFor(x => x.Status!)
                .Must(s => AllowedStatuses.Contains(s, StringComparer.Ordinal))
                .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}."));
        When(x => x.Assignee != null, () =>
            RuleFor(x => x.Assignee!).MaximumLength(120));
        When(x => x.EstimatedHours.HasValue, () =>
            RuleFor(x => x.EstimatedHours!.Value).GreaterThanOrEqualTo(0));
        When(x => x.DueDate != null, () =>
            RuleFor(x => x.DueDate!)
                .Must(d => DateOnly.TryParse(d, out _))
                .WithMessage("DueDate must be a valid date (yyyy-MM-dd)."));
    }
}
