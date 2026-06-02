using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.TimeTracking;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/gaps")]
[Authorize]
public sealed class GapsController : ControllerBase
{
    private readonly IGapsQuery _gaps;

    public GapsController(IGapsQuery gaps)
    {
        ArgumentNullException.ThrowIfNull(gaps);
        _gaps = gaps;
    }

    [HttpGet("today")]
    public async Task<IActionResult> Today([FromQuery] string timeZone, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (!IsValidTimeZone(timeZone))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["timeZone"] = ["Unknown IANA time zone."] }));

        var list = await _gaps.ReadTodayAsync(userId, timeZone, ct).ConfigureAwait(false);
        return Ok(list);
    }

    [HttpPost("{gapKey}/dismiss")]
    public async Task<IActionResult> Dismiss(string gapKey, [FromQuery] string timeZone, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (string.IsNullOrEmpty(gapKey) || gapKey.Length != 64)
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["gapKey"] = ["Must be exactly 64 characters."] }));

        if (!IsValidTimeZone(timeZone))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["timeZone"] = ["Unknown IANA time zone."] }));

        await _gaps.DismissAsync(userId, gapKey, timeZone, ct).ConfigureAwait(false);
        return NoContent();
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
