using FluentAssertions;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Common;
using TrackFlow.Domain.Projects;
using DomainTaskStatus = TrackFlow.Domain.Projects.TaskStatus;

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

    private static ProjectTask MakeTask(Guid projectId, string name, bool isBillable) =>
        ProjectTask.Create(projectId, name, TaskType.Category, DomainTaskStatus.Open, isBillable, null, null, null, Array.Empty<string>(), Clock);

    [Fact]
    public void Create_HappyPath_SetsAllProperties()
    {
        var task = MakeTask(ProjectId, "Design", true);

        task.Id.Should().NotBeEmpty();
        task.ProjectId.Should().Be(ProjectId);
        task.Name.Should().Be("Design");
        task.IsBillable.Should().BeTrue();
        task.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Create_ThrowsOnEmptyName()
    {
        var act = () => MakeTask(ProjectId, "", false);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Rename_UpdatesName()
    {
        var task = MakeTask(ProjectId, "Design", false);
        task.Rename("Dev", Clock);
        task.Name.Should().Be("Dev");
    }

    [Fact]
    public void SetBillable_TogglesFlag()
    {
        var task = MakeTask(ProjectId, "Design", false);
        task.SetBillable(true, Clock);
        task.IsBillable.Should().BeTrue();
        task.SetBillable(false, Clock);
        task.IsBillable.Should().BeFalse();
    }

    [Fact]
    public void SoftDelete_IsIdempotent()
    {
        var task = MakeTask(ProjectId, "Design", false);
        task.SoftDelete(Clock);
        task.SoftDelete(Clock);
        task.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Create_TrimsName()
    {
        var task = MakeTask(ProjectId, "  Design  ", false);
        task.Name.Should().Be("Design");
    }
}
