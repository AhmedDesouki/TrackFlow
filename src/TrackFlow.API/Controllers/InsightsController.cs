using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.TimeTracking;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/insights")]
[Authorize]
public sealed class InsightsController : ControllerBase
{
    private readonly IInsightsQuery _insights;

    public InsightsController(IInsightsQuery insights)
    {
        ArgumentNullException.ThrowIfNull(insights);
        _insights = insights;
    }

    [HttpGet("today")]
    public async Task<IActionResult> Today([FromQuery] string timeZone, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (!IsValidTimeZone(timeZone))
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["timeZone"] = ["Unknown IANA time zone."] }));

        var dto = await _insights.ReadTodayAsync(userId, timeZone, ct).ConfigureAwait(false);
        return Ok(dto);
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
