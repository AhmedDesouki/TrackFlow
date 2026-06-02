namespace TrackFlow.Application.Projects.DTOs;

public sealed record BudgetDto
{
    public required string Type { get; init; }
    public required decimal Amount { get; init; }
}
