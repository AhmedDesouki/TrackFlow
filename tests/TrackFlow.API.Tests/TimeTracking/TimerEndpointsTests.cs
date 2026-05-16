using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

[Collection("ApiTests")]
public sealed class TimerEndpointsTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private static readonly int[] ConcurrentStartCodes = [200, 201];
    private readonly TrackFlowApiFactory _factory;

    public TimerEndpointsTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient client, string token)> LoginAsync()
    {
        var anonClient = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anonClient);
        var client = TimeTrackingTestHelper.AuthorizedClient(_factory, token);
        return (client, token);
    }

    // ── GET /api/v1/timer ────────────────────────────────────────────────────

    [Fact]
    public async Task GetActive_NoTimer_Returns204()
    {
        var (client, _) = await LoginAsync();
        var response = await client.GetAsync(new Uri("/api/v1/timer", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task GetActive_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/api/v1/timer", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── POST /api/v1/timer/start ─────────────────────────────────────────────

    [Fact]
    public async Task Start_FirstTime_Returns201WithDto()
    {
        var (client, _) = await LoginAsync();
        var response = await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("isRunning").GetBoolean().Should().BeTrue();
        body.TryGetProperty("id", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Start_Idempotent_SecondCallReturns200WithSameId()
    {
        var (client, _) = await LoginAsync();

        var r1 = await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        r1.StatusCode.Should().Be(HttpStatusCode.Created);
        var id1 = JsonSerializer.Deserialize<JsonElement>(
            await r1.Content.ReadAsStringAsync(), Json).GetProperty("id").GetString();

        var r2 = await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        r2.StatusCode.Should().Be(HttpStatusCode.OK);
        var id2 = JsonSerializer.Deserialize<JsonElement>(
            await r2.Content.ReadAsStringAsync(), Json).GetProperty("id").GetString();

        id1.Should().Be(id2);
    }

    [Fact]
    public async Task Start_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .PostAsJsonAsync("/api/v1/timer/start", new { });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Start_Concurrent_LeavesExactlyOneActiveTimer()
    {
        var anonClient = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anonClient);

        // Fire two concurrent starts — exactly one should get 201, one 200
        var t1 = TimeTrackingTestHelper.AuthorizedClient(_factory, token)
            .PostAsJsonAsync("/api/v1/timer/start", new { });
        var t2 = TimeTrackingTestHelper.AuthorizedClient(_factory, token)
            .PostAsJsonAsync("/api/v1/timer/start", new { });

        var responses = await Task.WhenAll(t1, t2);

        var statusCodes = responses.Select(r => (int)r.StatusCode).OrderBy(c => c).ToList();
        statusCodes.Should().BeEquivalentTo(ConcurrentStartCodes);

        // Both return the same timer id
        var ids = new List<string>();
        foreach (var r in responses)
        {
            var body = JsonSerializer.Deserialize<JsonElement>(await r.Content.ReadAsStringAsync(), Json);
            ids.Add(body.GetProperty("id").GetString()!);
        }
        ids.Distinct().Should().HaveCount(1);
    }

    // ── POST /api/v1/timer/stop ──────────────────────────────────────────────

    [Fact]
    public async Task Stop_NoTimer_Returns404()
    {
        var (client, _) = await LoginAsync();
        var response = await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Stop_RunningTimer_Returns201WithTimeEntry()
    {
        var (client, _) = await LoginAsync();
        await client.PostAsJsonAsync("/api/v1/timer/start", new { });

        // Small delay to ensure elapsed > 0
        await Task.Delay(1100);

        var stopResponse = await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
        stopResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await stopResponse.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("id", out _).Should().BeTrue();
        body.GetProperty("durationSeconds").GetInt64().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task FullRoundTrip_StartStop_TimerClearedAfterStop()
    {
        var (client, _) = await LoginAsync();

        await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        await Task.Delay(1100);
        var stopResp = await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
        stopResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Timer should be gone
        var getResp = await client.GetAsync(new Uri("/api/v1/timer", UriKind.Relative));
        getResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ── PATCH /api/v1/timer ──────────────────────────────────────────────────

    [Fact]
    public async Task Update_NoTimer_Returns404()
    {
        var (client, _) = await LoginAsync();
        var response = await client.PatchAsJsonAsync("/api/v1/timer", new { description = "hello" });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_RunningTimer_UpdatesDescription()
    {
        var (client, _) = await LoginAsync();
        await client.PostAsJsonAsync("/api/v1/timer/start", new { });

        var patchResponse = await client.PatchAsJsonAsync("/api/v1/timer", new { description = "updated" });
        patchResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await patchResponse.Content.ReadAsStringAsync(), Json);
        body.GetProperty("description").GetString().Should().Be("updated");

        // Cleanup
        await Task.Delay(1100);
        await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
    }

    // ── Cross-user isolation ─────────────────────────────────────────────────

    [Fact]
    public async Task UserA_Timer_NotVisibleToUserB()
    {
        var anonClient = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anonClient);
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anonClient);

        var clientA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);
        var clientB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        await clientA.PostAsJsonAsync("/api/v1/timer/start", new { });

        var resp = await clientB.GetAsync(new Uri("/api/v1/timer", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Cleanup
        await Task.Delay(1100);
        await clientA.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
    }
}
