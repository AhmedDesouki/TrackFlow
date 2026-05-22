namespace TrackFlow.Domain.TimeTracking;

public enum TimerEventKind
{
    Start = 0,
    Stop = 1
}

public static class TimerEventKindExtensions
{
    public static string ToWire(this TimerEventKind k) => k switch
    {
        TimerEventKind.Start => "timer-start",
        TimerEventKind.Stop  => "timer-stop",
        _ => throw new ArgumentOutOfRangeException(nameof(k), k, null)
    };

    public static TimerEventKind FromWire(string s) => s switch
    {
        "timer-start" => TimerEventKind.Start,
        "timer-stop"  => TimerEventKind.Stop,
        _ => throw new ArgumentException($"Unknown timer event kind: '{s}'.", nameof(s))
    };
}
