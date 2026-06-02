using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public interface ITimerService
{
    Task<ActiveTimerDto?> GetActiveAsync(Guid userId, CancellationToken ct);
    Task<(ActiveTimerDto Dto, bool Created)> StartAsync(Guid userId, StartTimerRequest request, CancellationToken ct);
    Task<TimeEntryDto> StopAsync(Guid userId, CancellationToken ct);
    Task<ActiveTimerDto> UpdateAsync(Guid userId, UpdateTimerRequest request, CancellationToken ct);
}

public sealed record StartTimerRequest(Guid? ProjectId, Guid? TaskId, string? Description, bool? IsBillable);
public sealed record UpdateTimerRequest(string? Description, Guid? ProjectId, Guid? TaskId, bool? IsBillable, decimal? HourlyRate);
