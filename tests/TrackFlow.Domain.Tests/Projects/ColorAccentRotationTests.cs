using FluentAssertions;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class ColorAccentRotationTests
{
    [Fact]
    public void NextAvailable_ReturnsViolet_WhenNoExisting() =>
        ColorAccentRotation.NextAvailable([]).Should().Be("violet");

    [Fact]
    public void NextAvailable_ReturnsFirstUnused_InPaletteOrder()
    {
        ColorAccentRotation.NextAvailable(["violet"]).Should().Be("amber");
        ColorAccentRotation.NextAvailable(["violet", "amber"]).Should().Be("emerald");
        ColorAccentRotation.NextAvailable(["amber"]).Should().Be("violet");
    }

    [Fact]
    public void NextAvailable_RoundRobinFallback_WhenAllSixTaken()
    {
        var allSix = new[] { "violet", "amber", "emerald", "sky", "rose", "slate" };
        ColorAccentRotation.NextAvailable(allSix).Should().Be("violet");
    }

    [Fact]
    public void NextAvailable_RoundRobinUsesCountMod6()
    {
        var sevenExisting = new[] { "violet", "amber", "emerald", "sky", "rose", "slate", "violet" };
        ColorAccentRotation.NextAvailable(sevenExisting).Should().Be("amber");
    }

    [Fact]
    public void NextAvailable_IsDeterministicGivenSameInput()
    {
        var existing = new[] { "violet", "sky" };
        var first = ColorAccentRotation.NextAvailable(existing);
        var second = ColorAccentRotation.NextAvailable(existing);
        first.Should().Be(second).And.Be("amber");
    }

    [Fact]
    public void NextAvailable_ThrowsOnNullInput() =>
        FluentActions.Invoking(() => ColorAccentRotation.NextAvailable(null!))
            .Should().Throw<ArgumentNullException>();
}
