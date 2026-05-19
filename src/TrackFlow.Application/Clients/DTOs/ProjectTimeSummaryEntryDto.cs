namespace TrackFlow.Application.Clients.DTOs;

public sealed record ProjectTimeSummaryEntryDto(
    Guid ProjectId,
    string ProjectName,
    double Hours,
    double Amount,
    double BillableHours,
    double NonBillableHours);
