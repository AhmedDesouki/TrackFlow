using FluentValidation;

namespace TrackFlow.Application.Projects.Validators;

public sealed class UpdateProjectValidator : AbstractValidator<DTOs.UpdateProjectRequest>
{
    private static readonly string[] AllowedBudgetTypes = ["time", "money"];
    private static readonly string[] AllowedStatuses = ["active", "on-hold", "completed", "archived"];
    private static readonly string[] AllowedColors = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    public UpdateProjectValidator()
    {
        When(x => x.Name != null, () =>
            RuleFor(x => x.Name!).NotEmpty().Length(1, 120));
        When(x => x.Description != null, () =>
            RuleFor(x => x.Description!).MaximumLength(2000));
        When(x => x.Status != null, () =>
            RuleFor(x => x.Status!)
                .Must(s => AllowedStatuses.Contains(s, StringComparer.Ordinal))
                .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}."));

        When(x => x.Budget != null, () =>
        {
            RuleFor(x => x.Budget!.Type)
                .Must(t => AllowedBudgetTypes.Contains(t, StringComparer.Ordinal))
                .WithMessage($"Budget.Type must be one of: {string.Join(", ", AllowedBudgetTypes)}.");
            RuleFor(x => x.Budget!.Amount).GreaterThan(0)
                .WithMessage("Budget.Amount must be greater than zero.");
        });

        When(x => x.HourlyRate.HasValue, () =>
            RuleFor(x => x.HourlyRate!.Value).GreaterThanOrEqualTo(0));

        When(x => x.StartDate != null, () =>
            RuleFor(x => x.StartDate!)
                .Must(d => DateOnly.TryParse(d, out _))
                .WithMessage("StartDate must be a valid date (yyyy-MM-dd)."));
        When(x => x.Deadline != null, () =>
            RuleFor(x => x.Deadline!)
                .Must(d => DateOnly.TryParse(d, out _))
                .WithMessage("Deadline must be a valid date (yyyy-MM-dd)."));

        When(x => x.TeamMembers != null, () =>
        {
            RuleFor(x => x.TeamMembers!)
                .Must(m => m.Count == m.Distinct(StringComparer.OrdinalIgnoreCase).Count())
                .WithMessage("TeamMembers must not contain duplicates.");
            RuleForEach(x => x.TeamMembers!).NotEmpty().MaximumLength(120);
        });

        When(x => x.ColorAccent != null, () =>
            RuleFor(x => x.ColorAccent!)
                .Must(c => AllowedColors.Contains(c, StringComparer.Ordinal))
                .WithMessage($"ColorAccent must be one of: {string.Join(", ", AllowedColors)}."));
    }
}
