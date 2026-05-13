using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Auth.Dtos;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/whoami")]
[Authorize]
public sealed class WhoAmIController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? User.FindFirst("sub")?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value
                    ?? User.FindFirst("email")?.Value;

        if (sub is null || email is null || !Guid.TryParse(sub, out var userId))
            return Unauthorized();

        return Ok(new WhoAmIResponse(userId, email));
    }
}
