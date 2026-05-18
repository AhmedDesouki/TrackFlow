namespace TrackFlow.Application.Clients.DTOs;

public sealed record ClientListItemDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Industry { get; init; }
    public required string AvatarColor { get; init; }
    public required int ActiveProjectCount { get; init; }
    public required int TotalProjectCount { get; init; }
}
