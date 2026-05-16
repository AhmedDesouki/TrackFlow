using TrackFlow.Application.TimeTracking;
using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Infrastructure.Queries;

public sealed class TimesheetWeekQuery : ITimesheetService
{
    public Task<TimesheetWeekDto> ReadWeekAsync(
        Guid userId, DateOnly weekStarting, string timeZoneId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);
        var days = Enumerable.Range(0, 7)
            .Select(i => weekStarting.AddDays(i).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
            .ToList()
            .AsReadOnly();

        var result = new TimesheetWeekDto(weekStarting, days, []);
        return Task.FromResult(result);
    }

    public Task<UpdateTimesheetCellResult> UpdateCellAsync(
        Guid userId, UpdateTimesheetCellRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = new UpdateTimesheetCellResult(null, 0m, []);
        return Task.FromResult(result);
    }
}
