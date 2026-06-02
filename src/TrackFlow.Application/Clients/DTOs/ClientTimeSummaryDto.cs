namespace TrackFlow.Application.Clients.DTOs;

public sealed record ClientTimeSummaryDto(
    decimal TotalHours,
    decimal BillableHours,
    decimal NonBillableHours,
    decimal TotalAmount,
    IReadOnlyList<ProjectTimeSummaryEntryDto> ByProject);
