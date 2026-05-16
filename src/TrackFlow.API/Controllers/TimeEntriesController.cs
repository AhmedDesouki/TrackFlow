using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Domain.Common;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/time-entries")]
[Authorize]
public sealed class TimeEntriesController : ControllerBase
{
    private readonly ITimeEntryService _entries;

    public TimeEntriesController(ITimeEntryService entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries = entries;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string localDate,
        [FromQuery] string timeZone,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (!DateOnly.TryParseExact(localDate, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var date))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["localDate"] = ["Must be yyyy-MM-dd."] }));

        if (!IsValidTimeZone(timeZone))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["timeZone"] = ["Unknown IANA time zone."] }));

        var list = await _entries.ListByLocalDayAsync(userId, date, timeZone, ct).ConfigureAwait(false);
        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTimeEntryRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _entries.CreateManualAsync(userId, request, ct).ConfigureAwait(false);
            Response.Headers.Location = $"/api/v1/time-entries/{dto.Id}";
            return StatusCode(201, dto);
        }
        catch (OverlapException ex)
        {
            return Problem(statusCode: 409, title: "Interval conflict.", detail: ex.Message);
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["entry"] = [ex.Message] }));
        }
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTimeEntryRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _entries.EditAsync(userId, id, request, ct).ConfigureAwait(false);
            return Ok(dto);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Entry not found.");
        }
        catch (OverlapException ex)
        {
            return Problem(statusCode: 409, title: "Interval conflict.", detail: ex.Message);
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["entry"] = [ex.Message] }));
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await _entries.SoftDeleteAsync(userId, id, ct).ConfigureAwait(false);
            return NoContent();
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Entry not found.");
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
