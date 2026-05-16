namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record InsightsSummaryDto(
    DateOnly Date,
    long TotalSeconds,
    long BillableSeconds,
    long NonBillableSeconds,
    double BillableRatio,
    decimal EstimatedEarnings,
    bool ActiveTimerIncluded,
    string Currency);
