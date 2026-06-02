namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record WeekSummaryDto(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    long TotalSeconds,
    long BillableSeconds,
    long NonBillableSeconds,
    decimal EstimatedEarnings,
    IReadOnlyList<DayBreakdownDto> DailyBreakdown);
