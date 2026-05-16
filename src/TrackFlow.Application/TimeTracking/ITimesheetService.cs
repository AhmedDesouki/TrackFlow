using TrackFlow.Application.TimeTracking.DTOs;

namespace TrackFlow.Application.TimeTracking;

public interface ITimesheetService
{
    Task<TimesheetWeekDto> ReadWeekAsync(Guid userId, DateOnly weekStarting, string timeZoneId, CancellationToken ct);
    Task<UpdateTimesheetCellResult> UpdateCellAsync(Guid userId, UpdateTimesheetCellRequest request, CancellationToken ct);
}

public sealed record UpdateTimesheetCellRequest(
    Guid ProjectId,
    Guid? TaskId,
    DateOnly LocalDate,
    string TimeZone,
    decimal HoursValue,
    int? ConfirmedReplacementCount);

public sealed record UpdateTimesheetCellResult(
    Guid? NewEntryId,
    decimal HoursValue,
    IReadOnlyList<Guid> ReplacedEntryIds);

public sealed class ConfirmationRequiredException : Exception
{
    public int CandidateCount { get; }
    public ConfirmationRequiredException() : base("Confirmation required before replacing multiple entries.") { }
    public ConfirmationRequiredException(int candidateCount) : base("Confirmation required before replacing multiple entries.")
        => CandidateCount = candidateCount;
    public ConfirmationRequiredException(string message) : base(message) { }
    public ConfirmationRequiredException(string message, Exception innerException) : base(message, innerException) { }
}
