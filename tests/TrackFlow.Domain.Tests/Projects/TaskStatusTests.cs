using FluentAssertions;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class TaskStatusTests
{
    [Theory]
    [InlineData("open", DomainTaskStatus.Open)]
    [InlineData("in-progress", DomainTaskStatus.InProgress)]
    [InlineData("done", DomainTaskStatus.Done)]
    public void FromWire_parses_wire_strings(string wire, DomainTaskStatus expected) =>
        TaskStatusWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData("OPEN", DomainTaskStatus.Open)]
    [InlineData("IN-PROGRESS", DomainTaskStatus.InProgress)]
    [InlineData("in_progress", DomainTaskStatus.InProgress)]
    [InlineData("inprogress", DomainTaskStatus.InProgress)]
    [InlineData("DONE", DomainTaskStatus.Done)]
    public void FromWire_is_case_insensitive_and_variant_tolerant(string wire, DomainTaskStatus expected) =>
        TaskStatusWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData(DomainTaskStatus.Open, "open")]
    [InlineData(DomainTaskStatus.InProgress, "in-progress")]
    [InlineData(DomainTaskStatus.Done, "done")]
    public void ToWire_produces_wire_string(DomainTaskStatus status, string expected) =>
        TaskStatusWire.ToWire(status).Should().Be(expected);

    [Fact]
    public void Round_trip_all_values()
    {
        foreach (DomainTaskStatus s in Enum.GetValues<DomainTaskStatus>())
            TaskStatusWire.FromWire(TaskStatusWire.ToWire(s)).Should().Be(s);
    }
}
