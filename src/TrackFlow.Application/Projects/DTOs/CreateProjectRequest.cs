namespace TrackFlow.Application.Projects.DTOs;

public sealed record CreateProjectRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string? Status { get; init; }
    public required BudgetDto Budget { get; init; }
    public required double HourlyRate { get; init; }
    public required string StartDate { get; init; }
    public required string Deadline { get; init; }
    public IReadOnlyList<string>? TeamMembers { get; init; }
}
