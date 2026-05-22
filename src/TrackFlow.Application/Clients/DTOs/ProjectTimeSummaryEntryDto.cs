namespace TrackFlow.Application.Clients.DTOs;

public sealed record ProjectTimeSummaryEntryDto(
    Guid ProjectId,
    string ProjectName,
    decimal Hours,
    decimal Amount,
    decimal BillableHours,
    decimal NonBillableHours);
