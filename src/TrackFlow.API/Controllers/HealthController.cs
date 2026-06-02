using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Health.Dtos;
using TrackFlow.Application.Health.Services;
using TrackFlow.Domain.Abstractions;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    private readonly IDatabaseHealthChecker _checker;
    private readonly IClock _clock;

    public HealthController(IDatabaseHealthChecker checker, IClock clock)
    {
        _checker = checker;
        _clock = clock;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var (connected, latencyMs) = await _checker.CheckAsync(ct).ConfigureAwait(false);
        var response = new HealthResponse(
            connected ? "healthy" : "unhealthy",
            _clock.UtcNow,
            new DatabaseHealth(connected, latencyMs));
        return connected ? Ok(response) : StatusCode(503, response);
    }
}
