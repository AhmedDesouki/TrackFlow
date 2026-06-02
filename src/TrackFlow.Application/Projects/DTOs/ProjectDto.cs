namespace TrackFlow.Application.Projects.DTOs;

public sealed record ProjectDto
{
    public required Guid Id { get; init; }
    public required Guid ClientId { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Status { get; init; }
    public required BudgetDto Budget { get; init; }
    public required decimal HourlyRate { get; init; }
    public required decimal LoggedHours { get; init; }
    public required decimal LoggedAmount { get; init; }
    public required decimal BillableHours { get; init; }
    public required string StartDate { get; init; }
    public required string Deadline { get; init; }
    public required IReadOnlyList<string> TeamMembers { get; init; }
    public required IReadOnlyList<TaskDto> Tasks { get; init; }
    public required HealthIndicatorsDto Health { get; init; }
    public required string ColorAccent { get; init; }
}
