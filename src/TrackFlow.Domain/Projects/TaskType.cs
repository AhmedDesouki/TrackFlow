namespace TrackFlow.Domain.Projects;

public enum TaskType { Category, Deliverable }

public static class TaskTypeWire
{
    private static readonly Dictionary<string, TaskType> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["category"] = TaskType.Category,
            ["deliverable"] = TaskType.Deliverable,
        };

    public static TaskType FromWire(string value) =>
        Map.TryGetValue(value ?? "", out var result)
            ? result
            : throw new ArgumentOutOfRangeException(nameof(value), $"Unknown TaskType: '{value}'");

    public static string ToWire(TaskType type) => type switch
    {
        TaskType.Category => "category",
        TaskType.Deliverable => "deliverable",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
