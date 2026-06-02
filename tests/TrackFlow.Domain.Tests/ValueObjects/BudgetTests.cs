using FluentAssertions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.ValueObjects;

public sealed class BudgetTests
{
    [Fact]
    public void Hours_zero_throws()
    {
        var act = () => Budget.Hours(0m);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Money_negative_throws()
    {
        var act = () => Budget.Money(-1m);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Hours_creates_correct_type_and_amount()
    {
        var b = Budget.Hours(8m);
        b.Type.Should().Be(BudgetType.Time);
        b.Amount.Should().Be(8m);
    }

    [Fact]
    public void Money_creates_correct_type_and_amount()
    {
        var b = Budget.Money(150m);
        b.Type.Should().Be(BudgetType.Money);
        b.Amount.Should().Be(150m);
    }

    [Fact]
    public void Two_equal_budgets_are_value_equal()
    {
        var a = Budget.Hours(8m);
        var b = Budget.Hours(8m);
        a.Should().Be(b);
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Different_budgets_are_not_equal()
    {
        Budget.Hours(8m).Should().NotBe(Budget.Money(8m));
        Budget.Hours(4m).Should().NotBe(Budget.Hours(8m));
    }
}
