using FluentValidation;

namespace TrackFlow.Application.TimeTracking.Validators;

public sealed class UpdateTimesheetCellValidator : AbstractValidator<UpdateTimesheetCellRequest>
{
    public UpdateTimesheetCellValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.HoursValue).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.TimeZone)
            .NotEmpty()
            .Must(tz =>
            {
                try { TimeZoneInfo.FindSystemTimeZoneById(tz); return true; }
                catch (TimeZoneNotFoundException) { return false; }
            })
            .WithMessage("'{PropertyValue}' is not a recognized time zone.");
    }
}
