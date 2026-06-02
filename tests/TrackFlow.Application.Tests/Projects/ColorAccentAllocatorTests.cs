using FluentAssertions;
using TrackFlow.Application.Projects;

namespace TrackFlow.Application.Tests.Projects;

public sealed class ColorAccentAllocatorTests
{
    private static readonly IReadOnlyList<string> Palette =
        ["violet", "amber", "emerald", "sky", "rose", "slate"];

    private static ColorAccentAllocator CreateSut() => new(Palette);

    [Fact]
    public void Allocate_EmptyActiveList_ReturnsFirstPaletteColor()
    {
        var sut = CreateSut();
        sut.Allocate([]).Should().Be("violet");
    }

    [Fact]
    public void Allocate_VioletTaken_ReturnsAmber()
    {
        var sut = CreateSut();
        sut.Allocate(["violet"]).Should().Be("amber");
    }

    [Fact]
    public void Allocate_FirstFiveTaken_ReturnsSlate()
    {
        var sut = CreateSut();
        sut.Allocate(["violet", "amber", "emerald", "sky", "rose"]).Should().Be("slate");
    }

    [Fact]
    public void Allocate_AllSixTaken_ReturnsRoundRobinByCount()
    {
        var sut = CreateSut();
        var all = new[] { "violet", "amber", "emerald", "sky", "rose", "slate" };

        // count = 6 → index 6 % 6 = 0 → "violet"
        sut.Allocate(all).Should().Be("violet");
    }

    [Fact]
    public void Allocate_AllSixTakenWithSevenItems_ReturnsRoundRobinByCount()
    {
        var sut = CreateSut();
        // If somehow 7 items (duplicates don't normally happen, but count % 6 = 1 → "amber")
        var sevenItems = new[] { "violet", "amber", "emerald", "sky", "rose", "slate", "violet" };
        sut.Allocate(sevenItems).Should().Be("amber");
    }
}
