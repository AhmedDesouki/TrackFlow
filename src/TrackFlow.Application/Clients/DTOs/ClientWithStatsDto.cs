namespace TrackFlow.Application.Clients.DTOs;

public sealed record ClientWithStatsDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Industry { get; init; }
    public required string Email { get; init; }
    public string? Phone { get; init; }
    public string? Website { get; init; }
    public required string Notes { get; init; }
    public required string AvatarColor { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required ClientStatsDto Stats { get; init; }
}
