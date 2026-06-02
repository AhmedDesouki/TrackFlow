using FluentAssertions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class TaskTypeTests
{
    [Theory]
    [InlineData("category", TaskType.Category)]
    [InlineData("deliverable", TaskType.Deliverable)]
    public void FromWire_parses_wire_strings(string wire, TaskType expected) =>
        TaskTypeWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData("Category", TaskType.Category)]
    [InlineData("DELIVERABLE", TaskType.Deliverable)]
    public void FromWire_is_case_insensitive(string wire, TaskType expected) =>
        TaskTypeWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData(TaskType.Category, "category")]
    [InlineData(TaskType.Deliverable, "deliverable")]
    public void ToWire_produces_wire_string(TaskType type, string expected) =>
        TaskTypeWire.ToWire(type).Should().Be(expected);

    [Fact]
    public void Round_trip_all_values()
    {
        foreach (TaskType t in Enum.GetValues<TaskType>())
            TaskTypeWire.FromWire(TaskTypeWire.ToWire(t)).Should().Be(t);
    }
}
