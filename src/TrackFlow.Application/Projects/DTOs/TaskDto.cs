namespace TrackFlow.Application.Projects.DTOs;

public sealed record TaskDto
{
    public required Guid Id { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required string Status { get; init; }
    public required bool Billable { get; init; }
    public string? Assignee { get; init; }
    public double? EstimatedHours { get; init; }
    public required double LoggedHours { get; init; }
    public string? DueDate { get; init; }
}
