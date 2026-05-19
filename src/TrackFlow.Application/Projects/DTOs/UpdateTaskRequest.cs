namespace TrackFlow.Application.Projects.DTOs;

public sealed record UpdateTaskRequest
{
    public string? Name { get; init; }
    public string? Status { get; init; }
    public bool? Billable { get; init; }
    public string? Assignee { get; init; }
    public double? EstimatedHours { get; init; }
    public string? DueDate { get; init; }
}
