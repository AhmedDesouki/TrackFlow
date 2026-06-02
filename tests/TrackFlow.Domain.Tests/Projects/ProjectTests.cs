using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.ValueObjects;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class ProjectTests
{
    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FakeClock(Now);

    private static Project MakeProject(Guid userId, string name = "Alpha", string color = "violet", Money? rate = null) =>
        Project.Create(
            userId,
            Guid.NewGuid(),
            name,
            "",
            ProjectStatus.Active,
            Budget.Hours(8),
            rate,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            [],
            color,
            Clock);

    [Fact]
    public void Create_HappyPath_SetsAllProperties()
    {
        var userId = Guid.NewGuid();
        var project = MakeProject(userId, "Alpha", "violet", new Money(100m, "USD"));

        project.Id.Should().NotBeEmpty();
        project.UserId.Should().Be(userId);
        project.Name.Should().Be("Alpha");
        project.ColorAccent.Should().Be("violet");
        project.HourlyRate!.Amount.Should().Be(100m);
        project.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Create_ThrowsOnEmptyName()
    {
        var act = () => MakeProject(Guid.NewGuid(), "", "amber");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_ThrowsOnOffPaletteColor()
    {
        var act = () => MakeProject(Guid.NewGuid(), "X", "pink");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_ZeroRate_Succeeds()
    {
        var act = () => MakeProject(Guid.NewGuid(), "X", "sky", new Money(0m, "USD"));
        act.Should().NotThrow();
    }

    [Fact]
    public void Rename_UpdatesNameAndBumpsUpdatedAt()
    {
        var project = MakeProject(Guid.NewGuid(), "Alpha", "violet");
        var laterClock = new FakeClock(Now.AddMinutes(5));

        project.Rename("Beta", laterClock);

        project.Name.Should().Be("Beta");
        project.Timestamps.UpdatedAt.Should().Be(Now.AddMinutes(5));
    }

    [Fact]
    public void Rename_ThrowsOnEmptyName()
    {
        var project = MakeProject(Guid.NewGuid(), "Alpha", "violet");
        var act = () => project.Rename("", Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void SoftDelete_IsIdempotent()
    {
        var project = MakeProject(Guid.NewGuid(), "Alpha", "violet");
        project.SoftDelete(Clock);
        var act = () => project.SoftDelete(Clock);
        act.Should().NotThrow();
        project.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void SetColor_ThrowsOnInvalidColor()
    {
        var project = MakeProject(Guid.NewGuid(), "Alpha", "violet");
        var act = () => project.Recolor("neon", Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_AllAllowedColors_Succeed()
    {
        string[] colors = ["violet", "amber", "emerald", "sky", "rose", "slate"];
        foreach (var color in colors)
        {
            var act = () => MakeProject(Guid.NewGuid(), "X", color);
            act.Should().NotThrow($"{color} should be allowed");
        }
    }
}
