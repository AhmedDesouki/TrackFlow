using FluentValidation;
using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimeEntryService(ITimeEntryProjection projection) : ITimeEntryService
{
    public async Task<IReadOnlyList<TimeEntryDto>> ListByLocalDayAsync(
        Guid userId, DateOnly localDate, string timeZoneId, CancellationToken ct)
    {
        TimeZoneInfo tz;
        try
        {
            tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Unknown time zone: '{timeZoneId}'.");
        }

        var localMidnight = localDate.ToDateTime(TimeOnly.MinValue);
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(localMidnight, tz);
        var toUtc = fromUtc.AddDays(1);

        return await projection.ListInUtcWindowAsync(userId, fromUtc, toUtc, ct).ConfigureAwait(false);
    }

    public Task<TimeEntryDto> CreateManualAsync(Guid userId, CreateTimeEntryRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US2");

    public Task<TimeEntryDto> EditAsync(Guid userId, Guid entryId, UpdateTimeEntryRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US3");

    public Task SoftDeleteAsync(Guid userId, Guid entryId, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US3");
}
