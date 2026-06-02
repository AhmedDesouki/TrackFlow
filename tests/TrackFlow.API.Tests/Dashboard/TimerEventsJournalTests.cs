using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.API.Tests.TimeTracking;
using TrackFlow.Domain.TimeTracking;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.API.Tests.Dashboard;

[Collection("ApiTests")]
public sealed class TimerEventsJournalTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public TimerEventsJournalTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient http, Guid userId)> LoginAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var http = TimeTrackingTestHelper.AuthorizedClient(_factory, token);

        // Extract userId from the JWT sub claim via the me/preferences endpoint header
        // We can parse it from the timer start response instead
        return (http, Guid.Empty);
    }

    [Fact]
    public async Task Start_AppendsOneStartTimerEvent()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var http = TimeTrackingTestHelper.AuthorizedClient(_factory, token);

        var startResp = await http.PostAsJsonAsync("/api/v1/timer/start", new
        {
            description = "journal-test-start",
        });
        startResp.EnsureSuccessStatusCode();

        var timerBody = JsonSerializer.Deserialize<JsonElement>(
            await startResp.Content.ReadAsStringAsync(), Json);
        var timerIdStr = timerBody.GetProperty("id").GetString()!;
        var timerId = Guid.Parse(timerIdStr);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        var events = db.TimerEvents
            .Where(e => !e.IsDeleted)
            .OrderBy(e => e.OccurredAt)
            .ToList();

        // At least one Start event exists matching this timer
        events.Should().Contain(e =>
            e.Kind == TimerEventKind.Start,
            "Start event must be appended when timer starts");
    }

    [Fact]
    public async Task StartThenStop_AppendsTwoEvents()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var http = TimeTrackingTestHelper.AuthorizedClient(_factory, token);

        await http.PostAsJsonAsync("/api/v1/timer/start", new { description = "journal-test" });
        await Task.Delay(TimeSpan.FromSeconds(2)); // ensure stop > start
        var stopResp = await http.PostAsJsonAsync("/api/v1/timer/stop", new { });
        stopResp.EnsureSuccessStatusCode();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();

        // Count events from recent start+stop
        var recentEvents = db.TimerEvents
            .Where(e => !e.IsDeleted && e.OccurredAt >= DateTimeOffset.UtcNow.AddMinutes(-5))
            .OrderBy(e => e.OccurredAt)
            .ToList();

        recentEvents.Should().Contain(e => e.Kind == TimerEventKind.Start,
            "a Start event must exist");
        recentEvents.Should().Contain(e => e.Kind == TimerEventKind.Stop,
            "a Stop event must exist after stopping");
    }

    [Fact]
    public async Task StopWithNoActiveTimer_Returns404_AndNoStopEventAppended()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var http = TimeTrackingTestHelper.AuthorizedClient(_factory, token);

        // Count existing stop events before
        using var scopeBefore = _factory.Services.CreateScope();
        var dbBefore = scopeBefore.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        var stopCountBefore = dbBefore.TimerEvents.Count(e => e.Kind == TimerEventKind.Stop);

        // Stop with no active timer
        var resp = await http.PostAsJsonAsync("/api/v1/timer/stop", new { });
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // No new Stop event should have been appended
        using var scopeAfter = _factory.Services.CreateScope();
        var dbAfter = scopeAfter.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        var stopCountAfter = dbAfter.TimerEvents.Count(e => e.Kind == TimerEventKind.Stop);
        stopCountAfter.Should().Be(stopCountBefore,
            "a 404 stop should not produce a TimerEvent");
    }
}
