using TrackFlow.Domain.Common;

namespace TrackFlow.Domain.ValueObjects;

public sealed class Budget
{
    public BudgetType Type { get; }
    public decimal Amount { get; }

    private Budget(BudgetType type, decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Budget amount must be greater than zero.");
        Type = type;
        Amount = amount;
    }

    public static Budget Hours(decimal amount) => new(BudgetType.Time, amount);
    public static Budget Money(decimal amount) => new(BudgetType.Money, amount);

    public override bool Equals(object? obj) =>
        obj is Budget other && Type == other.Type && Amount == other.Amount;

    public override int GetHashCode() => HashCode.Combine(Type, Amount);
}
