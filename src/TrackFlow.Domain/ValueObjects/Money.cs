using System.Text.RegularExpressions;
using TrackFlow.Domain.Common;

namespace TrackFlow.Domain.ValueObjects;

public sealed record Money
{
    private static readonly Regex CurrencyRegex = new("^[A-Z]{3}$", RegexOptions.Compiled);

    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0)
            throw new DomainException("Money amount cannot be negative.");
        if (string.IsNullOrEmpty(currency) || !CurrencyRegex.IsMatch(currency))
            throw new DomainException("Currency must be a 3-character uppercase ISO 4217 code.");
        Amount = amount;
        Currency = currency;
    }

    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Currency != other.Currency)
            throw new DomainException($"Cannot add {Currency} and {other.Currency}.");
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Currency != other.Currency)
            throw new DomainException($"Cannot subtract {other.Currency} from {Currency}.");
        return new Money(Amount - other.Amount, Currency);
    }

    public Money Multiply(decimal scalar) => new(Amount * scalar, Currency);

    public static Money operator +(Money a, Money b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Add(b);
    }

    public static Money operator -(Money a, Money b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Subtract(b);
    }

    public static Money operator *(Money m, decimal scalar)
    {
        ArgumentNullException.ThrowIfNull(m);
        return m.Multiply(scalar);
    }
}
