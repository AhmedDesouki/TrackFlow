using Microsoft.AspNetCore.Identity;

namespace TrackFlow.Infrastructure.Persistence;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
}
