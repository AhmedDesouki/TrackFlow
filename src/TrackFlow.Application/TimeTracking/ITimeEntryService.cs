using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public interface ITimeEntryService
{
    Task<IReadOnlyList<TimeEntryDto>> ListByLocalDayAsync(Guid userId, DateOnly localDate, string timeZoneId, CancellationToken ct);
    Task<TimeEntryDto> CreateManualAsync(Guid userId, CreateTimeEntryRequest request, CancellationToken ct);
    Task<TimeEntryDto> EditAsync(Guid userId, Guid entryId, UpdateTimeEntryRequest request, CancellationToken ct);
    Task SoftDeleteAsync(Guid userId, Guid entryId, CancellationToken ct);
}

public sealed record CreateTimeEntryRequest(
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    string? Description,
    Guid? ProjectId,
    Guid? TaskId,
    bool IsBillable,
    decimal? HourlyRate);

public sealed record UpdateTimeEntryRequest(
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndedAt,
    string? Description,
    Guid? ProjectId,
    Guid? TaskId,
    bool? IsBillable,
    decimal? HourlyRate);
