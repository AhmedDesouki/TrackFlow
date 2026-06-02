namespace TrackFlow.Domain.ValueObjects;

public enum BudgetType { Time, Money }

public static class BudgetTypeWire
{
    private static readonly Dictionary<string, BudgetType> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["time"] = BudgetType.Time,
            ["money"] = BudgetType.Money,
        };

    public static BudgetType FromWire(string value) =>
        Map.TryGetValue(value ?? "", out var result)
            ? result
            : throw new ArgumentOutOfRangeException(nameof(value), $"Unknown BudgetType: '{value}'");

    public static string ToWire(BudgetType type) => type switch
    {
        BudgetType.Time => "time",
        BudgetType.Money => "money",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
