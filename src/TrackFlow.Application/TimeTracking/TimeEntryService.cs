using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimeEntryService : ITimeEntryService
{
    public Task<IReadOnlyList<TimeEntryDto>> ListByLocalDayAsync(Guid userId, DateOnly localDate, string timeZoneId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<TimeEntryDto>>([]);

    public Task<TimeEntryDto> CreateManualAsync(Guid userId, CreateTimeEntryRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US2");

    public Task<TimeEntryDto> EditAsync(Guid userId, Guid entryId, UpdateTimeEntryRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US3");

    public Task SoftDeleteAsync(Guid userId, Guid entryId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US3");
}
