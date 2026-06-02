namespace TrackFlow.Application.Clients.DTOs;

public sealed record ProjectCountByStatusDto
{
    public required int Active { get; init; }
    public required int OnHold { get; init; }
    public required int Completed { get; init; }
    public required int Archived { get; init; }
}

public sealed record ClientStatsDto
{
    public required ProjectCountByStatusDto ProjectCountByStatus { get; init; }
    public required decimal TotalHours { get; init; }
    public required decimal TotalAmount { get; init; }
}
