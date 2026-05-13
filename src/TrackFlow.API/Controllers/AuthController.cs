using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Auth.Dtos;
using TrackFlow.Application.Auth.Services;

namespace TrackFlow.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var outcome = await _auth.RegisterAsync(request, ct).ConfigureAwait(false);
        if (!outcome.Succeeded)
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["registration"] = outcome.Errors.ToArray() }));
        return StatusCode(201, outcome.Response);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var outcome = await _auth.LoginAsync(request, ct).ConfigureAwait(false);
        if (!outcome.Succeeded)
            return Unauthorized();
        return Ok(outcome.Response);
    }
}
