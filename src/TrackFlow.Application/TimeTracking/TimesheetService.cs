using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public sealed class TimesheetService : ITimesheetService
{
    private static readonly string[] DayNames = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public Task<TimesheetWeekDto> ReadWeekAsync(Guid userId, DateOnly weekStarting, string timeZoneId, CancellationToken ct)
    {
        var result = new TimesheetWeekDto(weekStarting, DayNames, []);
        return Task.FromResult(result);
    }

    public Task<UpdateTimesheetCellResult> UpdateCellAsync(Guid userId, UpdateTimesheetCellRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Implemented in US5");
}
