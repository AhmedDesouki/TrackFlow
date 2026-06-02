namespace TrackFlow.Application.Clients.DTOs;

public sealed record UpdateClientRequest
{
    public string? Name { get; init; }
    public string? Industry { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Website { get; init; }
    public string? Notes { get; init; }
}
