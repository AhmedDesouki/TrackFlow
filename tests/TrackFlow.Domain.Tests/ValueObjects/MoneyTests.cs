using FluentAssertions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.ValueObjects;

public sealed class MoneyTests
{
    [Fact]
    public void Constructor_AcceptsValidAmountAndCurrency()
    {
        var m = new Money(10.50m, "USD");
        m.Amount.Should().Be(10.50m);
        m.Currency.Should().Be("USD");
    }

    [Fact]
    public void Constructor_AcceptsZeroAmount()
    {
        var m = new Money(0m, "EUR");
        m.Amount.Should().Be(0m);
    }

    [Fact]
    public void Constructor_ThrowsOnNegativeAmount()
    {
        var act = () => new Money(-1m, "USD");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Constructor_ThrowsOnShortCurrency()
    {
        var act = () => new Money(10m, "US");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Constructor_ThrowsOnLowercaseCurrency()
    {
        var act = () => new Money(10m, "usd");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Constructor_ThrowsOnNumericCurrency()
    {
        var act = () => new Money(10m, "123");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Zero_ReturnsZeroAmount()
    {
        var m = Money.Zero("GBP");
        m.Amount.Should().Be(0m);
        m.Currency.Should().Be("GBP");
    }

    [Fact]
    public void Add_SameCurrency_ReturnsSummedAmount()
    {
        var a = new Money(10m, "USD");
        var b = new Money(5m, "USD");
        var result = a + b;
        result.Amount.Should().Be(15m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Add_DifferentCurrencies_Throws()
    {
        var a = new Money(10m, "USD");
        var b = new Money(5m, "EUR");
        var act = () => _ = a + b;
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Subtract_SameCurrency_ReturnsDifference()
    {
        var a = new Money(10m, "USD");
        var b = new Money(3m, "USD");
        var result = a - b;
        result.Amount.Should().Be(7m);
    }

    [Fact]
    public void Multiply_ByScalar_ReturnsScaledAmount()
    {
        var m = new Money(10m, "USD");
        var result = m * 1.5m;
        result.Amount.Should().Be(15m);
        result.Currency.Should().Be("USD");
    }
}
