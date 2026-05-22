namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record ProjectHealthDto(
    decimal BurnPercent,
    bool IsOverBudget,
    int DaysUntilDeadline);
