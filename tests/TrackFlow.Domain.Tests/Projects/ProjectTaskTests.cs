using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;

namespace TrackFlow.Domain.Tests.Projects;

public sealed class ProjectTaskTests
{
    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly IClock Clock = new FakeClock(Now);
    private static readonly Guid ProjectId = Guid.NewGuid();

    [Fact]
    public void Create_HappyPath_SetsAllProperties()
    {
        var task = ProjectTask.Create(ProjectId, "Design", true, Clock);

        task.Id.Should().NotBeEmpty();
        task.ProjectId.Should().Be(ProjectId);
        task.Name.Should().Be("Design");
        task.IsBillable.Should().BeTrue();
        task.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Create_ThrowsOnEmptyName()
    {
        var act = () => ProjectTask.Create(ProjectId, "", false, Clock);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Rename_UpdatesName()
    {
        var task = ProjectTask.Create(ProjectId, "Design", false, Clock);
        task.Rename("Dev", Clock);
        task.Name.Should().Be("Dev");
    }

    [Fact]
    public void SetBillable_TogglesFlag()
    {
        var task = ProjectTask.Create(ProjectId, "Design", false, Clock);
        task.SetBillable(true, Clock);
        task.IsBillable.Should().BeTrue();
        task.SetBillable(false, Clock);
        task.IsBillable.Should().BeFalse();
    }

    [Fact]
    public void SoftDelete_IsIdempotent()
    {
        var task = ProjectTask.Create(ProjectId, "Design", false, Clock);
        task.SoftDelete(Clock);
        task.SoftDelete(Clock);
        task.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Create_TrimsName()
    {
        var task = ProjectTask.Create(ProjectId, "  Design  ", false, Clock);
        task.Name.Should().Be("Design");
    }
}
