using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public interface ITimesheetWeekQuery
{
    Task<TimesheetWeekDto> ReadAsync(Guid userId, DateOnly weekStarting, TimeZoneInfo tz, CancellationToken ct);
}
