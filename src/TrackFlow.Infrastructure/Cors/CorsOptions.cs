using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace TrackFlow.Infrastructure.Cors;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    [Required, MinLength(1)]
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays",
        Justification = "Options class bound from configuration requires array setter.")]
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}
