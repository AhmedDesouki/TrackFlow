using FluentValidation;

namespace TrackFlow.Application.Projects.Validators;

public sealed class CreateProjectValidator : AbstractValidator<DTOs.CreateProjectRequest>
{
    private static readonly string[] AllowedBudgetTypes = ["time", "money"];
    private static readonly string[] AllowedStatuses = ["active", "on-hold", "completed", "archived"];

    public CreateProjectValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(1, 120);
        When(x => x.Description != null, () =>
            RuleFor(x => x.Description!).MaximumLength(2000));
        When(x => x.Status != null, () =>
            RuleFor(x => x.Status!)
                .Must(s => AllowedStatuses.Contains(s, StringComparer.Ordinal))
                .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}."));

        RuleFor(x => x.Budget).NotNull();
        When(x => x.Budget != null, () =>
        {
            RuleFor(x => x.Budget.Type)
                .Must(t => AllowedBudgetTypes.Contains(t, StringComparer.Ordinal))
                .WithMessage($"Budget.Type must be one of: {string.Join(", ", AllowedBudgetTypes)}.");
            RuleFor(x => x.Budget.Amount).GreaterThan(0)
                .WithMessage("Budget.Amount must be greater than zero.");
        });

        RuleFor(x => x.HourlyRate).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StartDate).NotEmpty()
            .Must(d => DateOnly.TryParse(d, out _))
            .WithMessage("StartDate must be a valid date (yyyy-MM-dd).");
        RuleFor(x => x.Deadline).NotEmpty()
            .Must(d => DateOnly.TryParse(d, out _))
            .WithMessage("Deadline must be a valid date (yyyy-MM-dd).");
        RuleFor(x => x).Must(x =>
        {
            if (!DateOnly.TryParse(x.StartDate, out var start)) return true;
            if (!DateOnly.TryParse(x.Deadline, out var end)) return true;
            return end >= start;
        }).WithName("deadline").WithMessage("Deadline must be on or after StartDate.");

        When(x => x.TeamMembers != null, () =>
        {
            RuleFor(x => x.TeamMembers!)
                .Must(m => m.Count == m.Distinct(StringComparer.OrdinalIgnoreCase).Count())
                .WithMessage("TeamMembers must not contain duplicates.");
            RuleForEach(x => x.TeamMembers!).NotEmpty().MaximumLength(120);
        });
    }
}
