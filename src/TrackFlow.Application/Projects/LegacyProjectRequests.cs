namespace TrackFlow.Application.Projects;

// Spec 002 request records — superseded by DTOs.CreateProjectRequest / DTOs.UpdateProjectRequest in Spec 004.
// Kept alive until ProjectsController is updated in T095.
public sealed record CreateProjectRequest(string Name, string Color, decimal? DefaultHourlyRate);
public sealed record UpdateProjectRequest(string? Name, string? Color, decimal? DefaultHourlyRate);
