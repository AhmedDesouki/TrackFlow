namespace TrackFlow.Application.Projects.DTOs;

public sealed record HealthIndicatorsDto
{
    public required decimal BurnPercent { get; init; }
    public required bool IsOverBudget { get; init; }
    public required int DaysUntilDeadline { get; init; }
}
