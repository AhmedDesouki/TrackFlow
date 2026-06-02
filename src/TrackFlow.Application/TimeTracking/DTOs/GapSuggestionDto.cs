namespace TrackFlow.Application.TimeTracking.DTOs;

public sealed record GapSuggestionDto(
    string Id,
    Guid? AfterEntryId,
    Guid? BeforeEntryId,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    long DurationSeconds,
    string Label);
