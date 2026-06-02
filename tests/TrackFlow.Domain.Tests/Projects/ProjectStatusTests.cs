using FluentAssertions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class ProjectStatusTests
{
    [Theory]
    [InlineData("active", ProjectStatus.Active)]
    [InlineData("on-hold", ProjectStatus.OnHold)]
    [InlineData("completed", ProjectStatus.Completed)]
    [InlineData("archived", ProjectStatus.Archived)]
    public void FromWire_parses_wire_strings(string wire, ProjectStatus expected) =>
        ProjectStatusWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData("ACTIVE", ProjectStatus.Active)]
    [InlineData("ON-HOLD", ProjectStatus.OnHold)]
    [InlineData("onhold", ProjectStatus.OnHold)]
    [InlineData("Completed", ProjectStatus.Completed)]
    public void FromWire_is_case_insensitive(string wire, ProjectStatus expected) =>
        ProjectStatusWire.FromWire(wire).Should().Be(expected);

    [Theory]
    [InlineData(ProjectStatus.Active, "active")]
    [InlineData(ProjectStatus.OnHold, "on-hold")]
    [InlineData(ProjectStatus.Completed, "completed")]
    [InlineData(ProjectStatus.Archived, "archived")]
    public void ToWire_produces_wire_string(ProjectStatus status, string expected) =>
        ProjectStatusWire.ToWire(status).Should().Be(expected);

    [Fact]
    public void Round_trip_all_values()
    {
        foreach (ProjectStatus s in Enum.GetValues<ProjectStatus>())
            ProjectStatusWire.FromWire(ProjectStatusWire.ToWire(s)).Should().Be(s);
    }
}
