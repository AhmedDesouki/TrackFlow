using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Common;
using TrackFlow.Application.TimeTracking;
using TrackFlow.Domain.TimeTracking;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/timer")]
[Authorize]
public sealed class TimerController : ControllerBase
{
    private readonly ITimerService _timer;

    public TimerController(ITimerService timer)
    {
        ArgumentNullException.ThrowIfNull(timer);
        _timer = timer;
    }

    [HttpGet]
    public async Task<IActionResult> GetActive(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var dto = await _timer.GetActiveAsync(userId, ct).ConfigureAwait(false);
        return dto is null ? NoContent() : Ok(dto);
    }

    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartTimerRequest? request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var (dto, created) = await _timer.StartAsync(userId, request ?? new StartTimerRequest(null, null, null, null), ct).ConfigureAwait(false);
        if (!created) return Ok(dto);
        Response.Headers.Location = "/api/v1/timer";
        return StatusCode(201, dto);
    }

    [HttpPost("stop")]
    public async Task<IActionResult> Stop(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var entry = await _timer.StopAsync(userId, ct).ConfigureAwait(false);
            return StatusCode(201, entry);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "No timer is running.");
        }
        catch (ZeroElapsedDomainException)
        {
            return Problem(statusCode: 422, title: "Cannot stop a timer with zero elapsed seconds.");
        }
    }

    [HttpPatch]
    public async Task<IActionResult> Update([FromBody] UpdateTimerRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _timer.UpdateAsync(userId, request, ct).ConfigureAwait(false);
            return Ok(dto);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "No timer is running.");
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
