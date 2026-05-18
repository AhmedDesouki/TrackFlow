namespace TrackFlow.Application.Clients.DTOs;

public sealed record CreateClientRequest
{
    public required string Name { get; init; }
    public required string Industry { get; init; }
    public required string Email { get; init; }
    public string? Phone { get; init; }
    public string? Website { get; init; }
    public string? Notes { get; init; }
    public string? AvatarColor { get; init; }
}
