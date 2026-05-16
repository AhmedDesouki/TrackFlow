using FluentValidation;

namespace TrackFlow.Application.Projects.Validators;

public sealed class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(200);
    }
}
