using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimerService : ITimerService
{
    public Task<ActiveTimerDto?> GetActiveAsync(Guid userId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US1");

    public Task<(ActiveTimerDto Dto, bool Created)> StartAsync(Guid userId, StartTimerRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US1");

    public Task<TimeEntryDto> StopAsync(Guid userId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US1");

    public Task<ActiveTimerDto> UpdateAsync(Guid userId, UpdateTimerRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US1");
}
