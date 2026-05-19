namespace TrackFlow.Application.Clients.DTOs;

public sealed record ClientTimeSummaryDto(
    double TotalHours,
    double BillableHours,
    double NonBillableHours,
    double TotalAmount,
    IReadOnlyList<ProjectTimeSummaryEntryDto> ByProject);
