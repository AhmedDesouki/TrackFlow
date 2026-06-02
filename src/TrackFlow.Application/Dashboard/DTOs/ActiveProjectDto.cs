namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record ActiveProjectDto(
    Guid Id,
    string Name,
    string ClientName,
    string Status,
    DashboardBudgetDto Budget,
    decimal HourlyRate,
    decimal LoggedHours,
    decimal LoggedAmount,
    decimal BillableHours,
    DateOnly Deadline,
    IReadOnlyList<string> TeamMembers,
    ProjectHealthDto Health,
    string ColorAccent);
