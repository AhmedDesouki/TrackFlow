using System.ComponentModel.DataAnnotations;

namespace TrackFlow.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 24)]
    public int AccessTokenLifetimeHours { get; set; } = 8;
}
