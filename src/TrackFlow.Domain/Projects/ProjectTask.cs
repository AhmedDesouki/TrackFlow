using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Projects;

public sealed class ProjectTask
{
    public Guid Id { get; private set; }
    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = "";
    public TaskType Type { get; private set; }
    public TaskStatus Status { get; private set; }
    public bool IsBillable { get; private set; }
    public string? Assignee { get; private set; }
    public decimal? EstimatedHours { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private ProjectTask() { }

    public static ProjectTask Create(
        Guid projectId,
        string name,
        TaskType type,
        TaskStatus status,
        bool isBillable,
        string? assignee,
        decimal? estimatedHours,
        DateOnly? dueDate,
        IReadOnlyList<string> parentTeam,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(parentTeam);
        ArgumentNullException.ThrowIfNull(clock);

        var trimmed = ValidateName(name);
        ValidateEstimate(estimatedHours);
        if (assignee is not null && !parentTeam.Contains(assignee, StringComparer.Ordinal))
            throw new DomainException($"Assignee '{assignee}' must be in the project's team members.");

        return new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = trimmed,
            Type = type,
            Status = status,
            IsBillable = isBillable,
            Assignee = assignee,
            EstimatedHours = estimatedHours,
            DueDate = dueDate,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false
        };
    }

    public void Rename(string newName, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Name = ValidateName(newName);
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetType(TaskType newType, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Type = newType;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetStatus(TaskStatus newStatus, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Status = newStatus;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetBillable(bool isBillable, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        IsBillable = isBillable;
        Timestamps = Timestamps.Touch(clock);
    }

    public void Assign(string? memberName, IEnumerable<string> parentTeam, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(parentTeam);
        ArgumentNullException.ThrowIfNull(clock);
        if (memberName is not null && !parentTeam.Contains(memberName, StringComparer.Ordinal))
            throw new DomainException($"Assignee '{memberName}' must be in the project's team members.");
        Assignee = memberName;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetEstimate(decimal? newEstimate, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ValidateEstimate(newEstimate);
        EstimatedHours = newEstimate;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetDueDate(DateOnly? newDueDate, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        DueDate = newDueDate;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SoftDelete(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (IsDeleted) return;
        IsDeleted = true;
        Timestamps = Timestamps.Touch(clock);
    }

    private static string ValidateName(string name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 120)
            throw new DomainException("Task name must be between 1 and 120 characters.");
        return trimmed;
    }

    private static void ValidateEstimate(decimal? estimate)
    {
        if (estimate is not null && estimate < 0)
            throw new DomainException("Estimated hours cannot be negative.");
    }
}
