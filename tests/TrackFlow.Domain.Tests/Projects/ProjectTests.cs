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

    [Fact]
    public void Create_HappyPath_SetsAllProperties()
    {
        var userId = Guid.NewGuid();
        var project = Project.Create(userId, "Alpha", "violet", new Money(100m, "USD"), Clock);

        project.Id.Should().NotBeEmpty();
        project.UserId.Should().Be(userId);
        project.Name.Should().Be("Alpha");
        project.Color.Should().Be("violet");
        project.DefaultHourlyRate!.Amount.Should().Be(100m);
        project.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Create_ThrowsOnEmptyName()
    {
        var act = () => Project.Create(Guid.NewGuid(), "", "amber", null, Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_ThrowsOnOffPaletteColor()
    {
        var act = () => Project.Create(Guid.NewGuid(), "X", "pink", null, Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_ZeroRate_Succeeds()
    {
        var act = () => Project.Create(Guid.NewGuid(), "X", "sky", new Money(0m, "USD"), Clock);
        act.Should().NotThrow();
    }

    [Fact]
    public void Rename_UpdatesNameAndBumpsUpdatedAt()
    {
        var project = Project.Create(Guid.NewGuid(), "Alpha", "violet", null, Clock);
        var laterClock = new FakeClock(Now.AddMinutes(5));

        project.Rename("Beta", laterClock);

        project.Name.Should().Be("Beta");
        project.Timestamps.UpdatedAt.Should().Be(Now.AddMinutes(5));
    }

    [Fact]
    public void Rename_ThrowsOnEmptyName()
    {
        var project = Project.Create(Guid.NewGuid(), "Alpha", "violet", null, Clock);
        var act = () => project.Rename("", Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void SoftDelete_IsIdempotent()
    {
        var project = Project.Create(Guid.NewGuid(), "Alpha", "violet", null, Clock);
        project.SoftDelete(Clock);
        var act = () => project.SoftDelete(Clock);
        act.Should().NotThrow();
        project.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void SetColor_ThrowsOnInvalidColor()
    {
        var project = Project.Create(Guid.NewGuid(), "Alpha", "violet", null, Clock);
        var act = () => project.SetColor("neon", Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_AllAllowedColors_Succeed()
    {
        string[] colors = ["violet", "amber", "emerald", "sky", "rose", "slate"];
        foreach (var color in colors)
        {
            var act = () => Project.Create(Guid.NewGuid(), "X", color, null, Clock);
            act.Should().NotThrow($"{color} should be allowed");
        }
    }
}
