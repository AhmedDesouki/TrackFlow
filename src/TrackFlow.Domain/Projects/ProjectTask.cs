using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Projects;

public sealed class ProjectTask
{
    public Guid Id { get; private set; }
    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = "";
    public bool IsBillable { get; private set; }
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private ProjectTask() { }

    public static ProjectTask Create(Guid projectId, string name, bool isBillable, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 200)
            throw new DomainException("Task name must be between 1 and 200 characters.");

        return new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = trimmed,
            IsBillable = isBillable,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }

    public void Rename(string newName, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var trimmed = newName?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 200)
            throw new DomainException("Task name must be between 1 and 200 characters.");
        Name = trimmed;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetBillable(bool isBillable, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        IsBillable = isBillable;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SoftDelete(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (IsDeleted) return;
        IsDeleted = true;
        Timestamps = Timestamps.Touch(clock);
    }
}
