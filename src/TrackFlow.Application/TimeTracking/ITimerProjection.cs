using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

/// <summary>
/// Infrastructure-side LINQ projections for timer-related DTOs.
/// Implementation lives in Infrastructure; interface stays in Application per Onion rules.
/// </summary>
public interface ITimerProjection
{
    Task<ActiveTimerDto?> GetActiveTimerDtoAsync(Guid userId, CancellationToken ct);
    Task<TimeEntryDto?> GetTimeEntryDtoAsync(Guid entryId, Guid userId, CancellationToken ct);
}
