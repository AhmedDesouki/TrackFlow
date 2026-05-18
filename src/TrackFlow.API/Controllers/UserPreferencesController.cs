using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Preferences;
using TrackFlow.Application.Preferences.DTOs;

namespace TrackFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/user/preferences")]
public sealed class UserPreferencesController : ControllerBase
{
    private readonly IUserPreferencesService _service;

    public UserPreferencesController(IUserPreferencesService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetPreferences(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.GetForUser(userId, ct).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateUserPreferencesRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            var result = await _service.Update(userId, request, ct).ConfigureAwait(false);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["lastSelectedClientId"] = ["not found"]
                })
            {
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
