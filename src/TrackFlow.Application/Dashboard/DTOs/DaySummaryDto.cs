namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record DaySummaryDto(
    DateOnly Date,
    long TotalSeconds,
    long BillableSeconds,
    long NonBillableSeconds,
    decimal EstimatedEarnings,
    int GoalPercent);
