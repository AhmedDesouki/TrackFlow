using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Projects;

public sealed class Project
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = "";
    public string Color { get; private set; } = "";
    public Money? DefaultHourlyRate { get; private set; }
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    private static readonly string[] AllowedColors = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    private ICollection<ProjectTask> _tasks = [];
    public IReadOnlyCollection<ProjectTask> Tasks => (IReadOnlyCollection<ProjectTask>)_tasks;

    private Project() { }

    public static Project Create(Guid userId, string name, string color, Money? defaultRate, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 200)
            throw new DomainException("Project name must be between 1 and 200 characters.");
        if (!AllowedColors.Contains(color))
            throw new DomainException($"Color '{color}' is not one of the allowed colors.");
        if (defaultRate is not null && defaultRate.Amount < 0)
            throw new DomainException("Default hourly rate cannot be negative.");

        return new Project
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = trimmed,
            Color = color,
            DefaultHourlyRate = defaultRate,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false,
            _tasks = []
        };
    }

    public void Rename(string newName, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var trimmed = newName?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > 200)
            throw new DomainException("Project name must be between 1 and 200 characters.");
        Name = trimmed;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetColor(string newColor, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (!AllowedColors.Contains(newColor))
            throw new DomainException($"Color '{newColor}' is not one of the allowed colors.");
        Color = newColor;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetDefaultRate(Money? newRate, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (newRate is not null && newRate.Amount < 0)
            throw new DomainException("Default hourly rate cannot be negative.");
        DefaultHourlyRate = newRate;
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
