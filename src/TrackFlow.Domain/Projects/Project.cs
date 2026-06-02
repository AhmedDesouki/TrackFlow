using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Projects;

public sealed class Project
{
    private static readonly string[] AllowedColors = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    private List<string> _teamMembers = [];
    private ICollection<ProjectTask> _tasks = [];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ClientId { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public ProjectStatus Status { get; private set; }
    public Budget Budget { get; private set; } = null!;
    public Money? HourlyRate { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly Deadline { get; private set; }
    public IReadOnlyList<string> TeamMembers => _teamMembers.AsReadOnly();
    public string ColorAccent { get; private set; } = "";
    public Timestamps Timestamps { get; private set; } = null!;
    public bool IsDeleted { get; private set; }

    public IReadOnlyCollection<ProjectTask> Tasks => (IReadOnlyCollection<ProjectTask>)_tasks;

    private Project() { }

    public static Project Create(
        Guid userId,
        Guid clientId,
        string name,
        string description,
        ProjectStatus status,
        Budget budget,
        Money? hourlyRate,
        DateOnly startDate,
        DateOnly deadline,
        IEnumerable<string> teamMembers,
        string colorAccent,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(clock);

        if (userId == Guid.Empty) throw new DomainException("UserId must not be empty.");
        if (clientId == Guid.Empty) throw new DomainException("ClientId must not be empty.");

        var trimmedName = ValidateName(name);
        var trimmedDesc = description?.Trim() ?? "";
        if (trimmedDesc.Length > 2000) throw new DomainException("Description must not exceed 2000 characters.");

        ValidateColorAccent(colorAccent);
        if (hourlyRate is not null && hourlyRate.Amount < 0)
            throw new DomainException("Hourly rate cannot be negative.");
        if (deadline < startDate) throw new DomainException("Deadline must be on or after StartDate.");

        var members = ValidateTeamMembers(teamMembers);

        return new Project
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ClientId = clientId,
            Name = trimmedName,
            Description = trimmedDesc,
            Status = status,
            Budget = budget,
            HourlyRate = hourlyRate,
            StartDate = startDate,
            Deadline = deadline,
            _teamMembers = members,
            ColorAccent = colorAccent,
            Timestamps = Timestamps.New(clock),
            IsDeleted = false,
            _tasks = []
        };
    }

    public void Rename(string newName, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Name = ValidateName(newName);
        Timestamps = Timestamps.Touch(clock);
    }

    public void UpdateDescription(string newDescription, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var trimmed = newDescription?.Trim() ?? "";
        if (trimmed.Length > 2000) throw new DomainException("Description must not exceed 2000 characters.");
        Description = trimmed;
        Timestamps = Timestamps.Touch(clock);
    }

    public void SetStatus(ProjectStatus newStatus, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Status = newStatus;
        Timestamps = Timestamps.Touch(clock);
    }

    public void ChangeBudget(Budget newBudget, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(newBudget);
        ArgumentNullException.ThrowIfNull(clock);
        Budget = newBudget;
        Timestamps = Timestamps.Touch(clock);
    }

    public void UpdateRate(Money? newRate, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (newRate is not null && newRate.Amount < 0)
            throw new DomainException("Hourly rate cannot be negative.");
        HourlyRate = newRate;
        Timestamps = Timestamps.Touch(clock);
    }

    public void Reschedule(DateOnly newStartDate, DateOnly newDeadline, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (newDeadline < newStartDate) throw new DomainException("Deadline must be on or after StartDate.");
        StartDate = newStartDate;
        Deadline = newDeadline;
        Timestamps = Timestamps.Touch(clock);
    }

    public IReadOnlyList<Guid> SetTeamMembers(IEnumerable<string> newMembers, IEnumerable<ProjectTask> currentTasks, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(currentTasks);
        ArgumentNullException.ThrowIfNull(clock);

        var newList = ValidateTeamMembers(newMembers);
        var removed = new HashSet<string>(_teamMembers, StringComparer.Ordinal)
            .Except(newList, StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        var reconciledIds = new List<Guid>();
        foreach (var task in currentTasks)
        {
            if (task.Assignee is not null && removed.Contains(task.Assignee))
            {
                task.Assign(null, newList, clock);
                reconciledIds.Add(task.Id);
            }
        }

        _teamMembers = newList;
        Timestamps = Timestamps.Touch(clock);
        return reconciledIds.AsReadOnly();
    }

    public void AddTeamMember(string memberName, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (string.IsNullOrWhiteSpace(memberName))
            throw new DomainException("Team member name must not be blank.");
        var trimmed = memberName.Trim();
        if (_teamMembers.Contains(trimmed, StringComparer.Ordinal))
            throw new DomainException($"Team member '{trimmed}' is already in the project.");
        _teamMembers.Add(trimmed);
        Timestamps = Timestamps.Touch(clock);
    }

    public void Recolor(string newColorAccent, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ValidateColorAccent(newColorAccent);
        ColorAccent = newColorAccent;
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
            throw new DomainException("Project name must be between 1 and 120 characters.");
        return trimmed;
    }

    private static void ValidateColorAccent(string colorAccent)
    {
        if (!AllowedColors.Contains(colorAccent, StringComparer.Ordinal))
            throw new DomainException($"ColorAccent '{colorAccent}' is not in the allowed palette.");
    }

    private static List<string> ValidateTeamMembers(IEnumerable<string>? members)
    {
        var list = new List<string>();
        if (members is null) return list;
        foreach (var m in members)
        {
            if (string.IsNullOrWhiteSpace(m))
                throw new DomainException("Team member names must not be blank.");
            if (list.Contains(m.Trim(), StringComparer.Ordinal))
                throw new DomainException($"Duplicate team member '{m.Trim()}'.");
            list.Add(m.Trim());
        }
        return list;
    }
}
