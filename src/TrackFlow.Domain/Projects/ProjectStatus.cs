namespace TrackFlow.Domain.Projects;

public enum ProjectStatus { Active, OnHold, Completed, Archived }

public static class ProjectStatusWire
{
    private static readonly Dictionary<string, ProjectStatus> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["active"] = ProjectStatus.Active,
            ["on-hold"] = ProjectStatus.OnHold,
            ["onhold"] = ProjectStatus.OnHold,
            ["completed"] = ProjectStatus.Completed,
            ["archived"] = ProjectStatus.Archived,
        };

    public static ProjectStatus FromWire(string value) =>
        Map.TryGetValue(value ?? "", out var result)
            ? result
            : throw new ArgumentOutOfRangeException(nameof(value), $"Unknown ProjectStatus: '{value}'");

    public static string ToWire(ProjectStatus status) => status switch
    {
        ProjectStatus.Active => "active",
        ProjectStatus.OnHold => "on-hold",
        ProjectStatus.Completed => "completed",
        ProjectStatus.Archived => "archived",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
