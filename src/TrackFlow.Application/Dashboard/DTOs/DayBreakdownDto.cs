namespace TrackFlow.Application.Dashboard.DTOs;

public sealed record DayBreakdownDto(
    DateOnly Date,
    long TotalSeconds,
    long BillableSeconds);
