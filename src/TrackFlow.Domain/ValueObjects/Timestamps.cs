using TrackFlow.Domain.Abstractions;

namespace TrackFlow.Domain.ValueObjects;

public sealed record Timestamps
{
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; }

    private Timestamps(DateTimeOffset createdAt, DateTimeOffset updatedAt, bool isDeleted)
    {
        if (createdAt.Offset != TimeSpan.Zero)
            throw new ArgumentException("CreatedAt must be UTC.", nameof(createdAt));
        if (updatedAt.Offset != TimeSpan.Zero)
            throw new ArgumentException("UpdatedAt must be UTC.", nameof(updatedAt));
        if (updatedAt < createdAt)
            throw new ArgumentException("UpdatedAt must be >= CreatedAt.", nameof(updatedAt));

        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        IsDeleted = isDeleted;
    }

    // EF Core uses this constructor — IsDeleted is Ignored in all entity configurations
    private Timestamps(DateTimeOffset createdAt, DateTimeOffset updatedAt)
        : this(createdAt, updatedAt, false) { }

    public static Timestamps New(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var now = clock.UtcNow;
        return new Timestamps(now, now, false);
    }

    public Timestamps Touch(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (IsDeleted)
            throw new InvalidOperationException("Cannot touch a deleted record.");
        return this with { UpdatedAt = clock.UtcNow };
    }

    public Timestamps MarkDeleted(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (IsDeleted)
            throw new InvalidOperationException("Record is already deleted.");
        return this with { UpdatedAt = clock.UtcNow, IsDeleted = true };
    }
}
