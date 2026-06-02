using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/timesheet")]
[Authorize]
public sealed class TimesheetController : ControllerBase
{
    private readonly ITimesheetService _timesheet;

    public TimesheetController(ITimesheetService timesheet)
    {
        ArgumentNullException.ThrowIfNull(timesheet);
        _timesheet = timesheet;
    }

    [HttpGet]
    public async Task<IActionResult> GetWeek(
        [FromQuery] string weekStarting,
        [FromQuery] string timeZone,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (!DateOnly.TryParseExact(weekStarting, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var date))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["weekStarting"] = ["Must be yyyy-MM-dd."] }));

        if (date.DayOfWeek != DayOfWeek.Monday)
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["weekStarting"] = ["Must be a Monday."] }));

        if (!IsValidTimeZone(timeZone))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["timeZone"] = ["Unknown IANA time zone."] }));

        var dto = await _timesheet.ReadWeekAsync(userId, date, timeZone, ct).ConfigureAwait(false);
        return Ok(dto);
    }

    [HttpPatch("cell")]
    public async Task<IActionResult> UpdateCell([FromBody] UpdateTimesheetCellRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var result = await _timesheet.UpdateCellAsync(userId, request, ct).ConfigureAwait(false);
            return Ok(result);
        }
        catch (ConfirmationRequiredException ex)
        {
            var pd = new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["confirmationRequired"] = [ex.CandidateCount.ToString(CultureInfo.InvariantCulture)],
                })
            {
                Status = 409,
                Title = "Confirmation required.",
            };
            return new ObjectResult(pd) { StatusCode = 409 };
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Project or task not found.");
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out userId);
    }

    private static bool IsValidTimeZone(string id)
    {
        try { TimeZoneInfo.FindSystemTimeZoneById(id); return true; }
        catch (TimeZoneNotFoundException) { return false; }
    }
}
