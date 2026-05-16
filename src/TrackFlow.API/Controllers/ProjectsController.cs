using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Common;
using TrackFlow.Application.Projects;
using TrackFlow.Domain.Common;

namespace TrackFlow.API.Controllers;

[ApiController]
[Authorize]
public sealed class ProjectsController : ControllerBase
{
    private readonly IProjectService _projects;
    private readonly IProjectTaskService _tasks;

    public ProjectsController(IProjectService projects, IProjectTaskService tasks)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(tasks);
        _projects = projects;
        _tasks = tasks;
    }

    [HttpGet("api/v1/projects")]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var list = await _projects.ListAsync(userId, ct).ConfigureAwait(false);
        return Ok(list);
    }

    [HttpPost("api/v1/projects")]
    public async Task<IActionResult> Create([FromBody] CreateProjectRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _projects.CreateAsync(userId, request, ct).ConfigureAwait(false);
            Response.Headers.Location = $"/api/v1/projects/{dto.Id}";
            return StatusCode(201, dto);
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["project"] = [ex.Message] }));
        }
    }

    [HttpPatch("api/v1/projects/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjectRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _projects.UpdateAsync(userId, id, request, ct).ConfigureAwait(false);
            return Ok(dto);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Project not found.");
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["project"] = [ex.Message] }));
        }
    }

    [HttpDelete("api/v1/projects/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await _projects.SoftDeleteAsync(userId, id, ct).ConfigureAwait(false);
            return NoContent();
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Project not found.");
        }
    }

    [HttpPost("api/v1/projects/{projectId:guid}/tasks")]
    public async Task<IActionResult> CreateTask(Guid projectId, [FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _tasks.CreateAsync(userId, projectId, request, ct).ConfigureAwait(false);
            Response.Headers.Location = $"/api/v1/tasks/{dto.Id}";
            return StatusCode(201, dto);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Project not found.");
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["task"] = [ex.Message] }));
        }
    }

    [HttpPatch("api/v1/tasks/{id:guid}")]
    public async Task<IActionResult> UpdateTask(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var dto = await _tasks.UpdateAsync(userId, id, request, ct).ConfigureAwait(false);
            return Ok(dto);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Task not found.");
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["task"] = [ex.Message] }));
        }
    }

    [HttpDelete("api/v1/tasks/{id:guid}")]
    public async Task<IActionResult> DeleteTask(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await _tasks.SoftDeleteAsync(userId, id, ct).ConfigureAwait(false);
            return NoContent();
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Task not found.");
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
