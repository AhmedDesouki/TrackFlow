using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

/// <summary>
/// Infrastructure-side LINQ projections for time entry DTOs.
/// Implementation in Infrastructure; interface stays in Application per Onion rules.
/// </summary>
public interface ITimeEntryProjection
{
    Task<IReadOnlyList<TimeEntryDto>> ListInUtcWindowAsync(
        Guid userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken ct);

    Task<TimeEntryDto?> GetEntryDtoAsync(Guid entryId, Guid userId, CancellationToken ct);
}
