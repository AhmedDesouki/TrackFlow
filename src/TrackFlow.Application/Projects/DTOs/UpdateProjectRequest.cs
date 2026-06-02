namespace TrackFlow.Application.Projects.DTOs;

public sealed record UpdateProjectRequest
{
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? Status { get; init; }
    public BudgetDto? Budget { get; init; }
    public double? HourlyRate { get; init; }
    public string? StartDate { get; init; }
    public string? Deadline { get; init; }
    public IReadOnlyList<string>? TeamMembers { get; init; }
    public string? ColorAccent { get; init; }
}
