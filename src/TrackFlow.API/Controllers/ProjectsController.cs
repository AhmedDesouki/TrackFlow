using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackFlow.Application.Common;
using TrackFlow.Application.Projects;
using TrackFlow.Application.Projects.DTOs;
using TrackFlow.Application.Projects.Exceptions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;

namespace TrackFlow.API.Controllers;

[ApiController]
[Authorize]
public sealed class ProjectsController : ControllerBase
{
    private readonly IProjectService _projects;
    private readonly IProjectTaskService _tasks;
    private readonly IClientProjectsQuery _clientProjects;
    private readonly IClientRepository _clientRepo;
    private readonly IValidator<CreateProjectRequest> _createValidator;
    private readonly IValidator<UpdateProjectRequest> _updateValidator;
    private readonly IValidator<CreateTaskRequest> _createTaskValidator;
    private readonly IValidator<UpdateTaskRequest> _updateTaskValidator;

    public ProjectsController(
        IProjectService projects,
        IProjectTaskService tasks,
        IClientProjectsQuery clientProjects,
        IClientRepository clientRepo,
        IValidator<CreateProjectRequest> createValidator,
        IValidator<UpdateProjectRequest> updateValidator,
        IValidator<CreateTaskRequest> createTaskValidator,
        IValidator<UpdateTaskRequest> updateTaskValidator)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(clientProjects);
        ArgumentNullException.ThrowIfNull(clientRepo);
        ArgumentNullException.ThrowIfNull(createValidator);
        ArgumentNullException.ThrowIfNull(updateValidator);
        ArgumentNullException.ThrowIfNull(createTaskValidator);
        ArgumentNullException.ThrowIfNull(updateTaskValidator);
        _projects = projects;
        _tasks = tasks;
        _clientProjects = clientProjects;
        _clientRepo = clientRepo;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _createTaskValidator = createTaskValidator;
        _updateTaskValidator = updateTaskValidator;
    }

    [HttpGet("api/v1/projects")]
    public async Task<IActionResult> List([FromQuery] bool includeInactive = false, CancellationToken ct = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var list = await _projects.ListAsync(userId, ct, includeInactive).ConfigureAwait(false);
        return Ok(list);
    }

    [HttpGet("api/v1/clients/{clientId:guid}/projects")]
    public async Task<IActionResult> ListClientProjects(Guid clientId, [FromQuery] bool showArchived = false, CancellationToken ct = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var client = await _clientRepo.GetById(clientId, userId, ct).ConfigureAwait(false);
        if (client is null) return Problem(statusCode: 404, title: "Client not found.");

        var projects = await _clientProjects.Run(userId, clientId, showArchived, ct).ConfigureAwait(false);
        return Ok(projects);
    }

    [HttpPost("api/v1/clients/{clientId:guid}/projects")]
    public async Task<IActionResult> CreateProject(Guid clientId, [FromBody] CreateProjectRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var validation = await _createValidator.ValidateAsync(request, ct).ConfigureAwait(false);
        if (!validation.IsValid)
            throw new FluentValidation.ValidationException(validation.Errors);

        try
        {
            var dto = await _projects.Create(userId, clientId, request, ct).ConfigureAwait(false);
            Response.Headers.Location = $"/api/v1/projects/{dto.Id}";
            return StatusCode(201, dto);
        }
        catch (NotFoundException)
        {
            return Problem(statusCode: 404, title: "Client not found.");
        }
        catch (DomainException ex)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["project"] = [ex.Message] }));
        }
    }

    [HttpGet("api/v1/projects/{id:guid}")]
    public async Task<IActionResult> GetProject(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var dto = await _projects.GetById(userId, id, ct).ConfigureAwait(false);
        return dto is null ? Problem(statusCode: 404, title: "Project not found.") : Ok(dto);
    }

    [HttpPatch("api/v1/projects/{id:guid}")]
    public async Task<IActionResult> UpdateProject(Guid id, [FromBody] UpdateProjectRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var validation = await _updateValidator.ValidateAsync(request, ct).ConfigureAwait(false);
        if (!validation.IsValid)
            throw new FluentValidation.ValidationException(validation.Errors);

        try
        {
            var dto = await _projects.Update(userId, id, request, ct).ConfigureAwait(false);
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

        var validation = await _createTaskValidator.ValidateAsync(request, ct).ConfigureAwait(false);
        if (!validation.IsValid)
            throw new FluentValidation.ValidationException(validation.Errors);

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

        var validation = await _updateTaskValidator.ValidateAsync(request, ct).ConfigureAwait(false);
        if (!validation.IsValid)
            throw new FluentValidation.ValidationException(validation.Errors);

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
