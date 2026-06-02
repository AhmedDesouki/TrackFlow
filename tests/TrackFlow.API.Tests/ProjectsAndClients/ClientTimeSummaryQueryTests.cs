using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.Application.Clients;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Clients;
using TrackFlow.Domain.Projects;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Domain.ValueObjects;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.API.Tests.ProjectsAndClients;

// Placed in API.Tests because ClientTimeSummaryQuery uses EF.Functions.DateDiffSecond
// (SQL Server-specific), which cannot execute with an in-memory test provider.
[Collection("ApiTests")]
public sealed class ClientTimeSummaryQueryTests : IClassFixture<TrackFlowApiFactory>
{
    private readonly TrackFlowApiFactory _factory;

    // Fixed point in time used for all entity creation and entry ranges.
    private static readonly DateTimeOffset T0 = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly FakeClock Clock = new();

    public ClientTimeSummaryQueryTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public async Task WhenClientNotFound_ReturnsNull()
    {
        using var scope = _factory.Services.CreateScope();
        var query = scope.ServiceProvider.GetRequiredService<IClientTimeSummaryQuery>();

        var result = await query.Run(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task WhenClientBelongsToOtherUser_ReturnsNull()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        var query = scope.ServiceProvider.GetRequiredService<IClientTimeSummaryQuery>();

        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var client = Client.Create(owner, $"CrossUser-{Guid.NewGuid():N}", "Tech",
            "x@y.invalid", null, null, null, "violet", Clock);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var result = await query.Run(other, client.Id, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task TwoProjects_FourEntries_AggregatesCorrectly()
    {
        // Seed: 2 projects under one client, 4 time entries split across them.
        //
        // Project A: entry A1 (2h billable @$50 → $100) + entry A2 (1h non-billable)
        //   → hours=3.0, billable=2.0, nonBillable=1.0, amount=100.0
        //
        // Project B: entry B1 (1h billable @$100 → $100) + entry B2 (30m billable @$100 → $50)
        //   → hours=1.5, billable=1.5, nonBillable=0.0, amount=150.0
        //
        // Summary: totalHours=4.5, billableHours=3.5, nonBillableHours=1.0, totalAmount=250.0

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        var query = scope.ServiceProvider.GetRequiredService<IClientTimeSummaryQuery>();

        var userId = Guid.NewGuid();
        var client = Client.Create(userId, $"SummaryClient-{Guid.NewGuid():N}", "Tech",
            "s@t.invalid", null, null, null, "violet", Clock);
        db.Clients.Add(client);

        var projA = Project.Create(userId, client.Id, "Alpha", "", ProjectStatus.Active,
            Budget.Money(5000m), new Money(50m, "USD"),
            new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), [], "violet", Clock);

        var projB = Project.Create(userId, client.Id, "Beta", "", ProjectStatus.Active,
            Budget.Hours(100m), new Money(100m, "USD"),
            new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), [], "amber", Clock);

        db.Projects.AddRange(projA, projB);

        var entryA1 = TimeEntry.CreateManual(userId,
            new TimeRange(T0, T0.AddHours(2)),
            "", projA.Id, null, true, new Money(50m, "USD"), Clock);

        var entryA2 = TimeEntry.CreateManual(userId,
            new TimeRange(T0.AddHours(3), T0.AddHours(4)),
            "", projA.Id, null, false, null, Clock);

        var entryB1 = TimeEntry.CreateManual(userId,
            new TimeRange(T0, T0.AddHours(1)),
            "", projB.Id, null, true, new Money(100m, "USD"), Clock);

        var entryB2 = TimeEntry.CreateManual(userId,
            new TimeRange(T0.AddHours(4), T0.AddHours(4).AddMinutes(30)),
            "", projB.Id, null, true, new Money(100m, "USD"), Clock);

        db.TimeEntries.AddRange(entryA1, entryA2, entryB1, entryB2);
        await db.SaveChangesAsync();

        var result = await query.Run(userId, client.Id, CancellationToken.None);

        result.Should().NotBeNull();
        result!.TotalHours.Should().BeApproximately(4.5m, 0.001m);
        result.BillableHours.Should().BeApproximately(3.5m, 0.001m);
        result.NonBillableHours.Should().BeApproximately(1.0m, 0.001m);
        result.TotalAmount.Should().BeApproximately(250.0m, 0.001m);
        result.ByProject.Should().HaveCount(2);

        var rowA = result.ByProject.Single(r => r.ProjectId == projA.Id);
        rowA.ProjectName.Should().Be("Alpha");
        rowA.Hours.Should().BeApproximately(3.0m, 0.001m);
        rowA.BillableHours.Should().BeApproximately(2.0m, 0.001m);
        rowA.NonBillableHours.Should().BeApproximately(1.0m, 0.001m);
        rowA.Amount.Should().BeApproximately(100.0m, 0.001m);

        var rowB = result.ByProject.Single(r => r.ProjectId == projB.Id);
        rowB.ProjectName.Should().Be("Beta");
        rowB.Hours.Should().BeApproximately(1.5m, 0.001m);
        rowB.BillableHours.Should().BeApproximately(1.5m, 0.001m);
        rowB.NonBillableHours.Should().BeApproximately(0.0m, 0.001m);
        rowB.Amount.Should().BeApproximately(150.0m, 0.001m);
    }
}
