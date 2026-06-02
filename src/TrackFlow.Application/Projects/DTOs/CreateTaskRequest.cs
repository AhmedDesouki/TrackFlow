namespace TrackFlow.Application.Projects.DTOs;

public sealed record CreateTaskRequest
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public string? Status { get; init; }
    public bool Billable { get; init; } = true;
    public string? Assignee { get; init; }
    public double? EstimatedHours { get; init; }
    public string? DueDate { get; init; }
}
