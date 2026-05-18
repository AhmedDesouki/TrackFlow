using FluentAssertions;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.ValueObjects;

public sealed class BudgetTypeTests
{
    [Theory]
    [InlineData("time", BudgetType.Time)]
    [InlineData("money", BudgetType.Money)]
    public void FromWire_parses_wire_strings(string wire, BudgetType expected) =>
        BudgetTypeWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData("TIME", BudgetType.Time)]
    [InlineData("Money", BudgetType.Money)]
    public void FromWire_is_case_insensitive(string wire, BudgetType expected) =>
        BudgetTypeWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData(BudgetType.Time, "time")]
    [InlineData(BudgetType.Money, "money")]
    public void ToWire_produces_wire_string(BudgetType type, string expected) =>
        BudgetTypeWire.ToWire(type).Should().Be(expected);

    [Fact]
    public void Round_trip_all_values()
    {
        foreach (BudgetType t in Enum.GetValues<BudgetType>())
            BudgetTypeWire.FromWire(BudgetTypeWire.ToWire(t)).Should().Be(t);
    }
}
