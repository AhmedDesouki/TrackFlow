namespace TrackFlow.Domain.Projects;

public enum TaskStatus { Open, InProgress, Done }

public static class TaskStatusWire
{
    private static readonly Dictionary<string, TaskStatus> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["open"] = TaskStatus.Open,
            ["in-progress"] = TaskStatus.InProgress,
            ["in_progress"] = TaskStatus.InProgress,
            ["inprogress"] = TaskStatus.InProgress,
            ["done"] = TaskStatus.Done,
        };

    public static TaskStatus FromWire(string value) =>
        Map.TryGetValue(value ?? "", out var result)
            ? result
            : throw new ArgumentOutOfRangeException(nameof(value), $"Unknown TaskStatus: '{value}'");

    public static string ToWire(TaskStatus status) => status switch
    {
        TaskStatus.Open => "open",
        TaskStatus.InProgress => "in-progress",
        TaskStatus.Done => "done",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
