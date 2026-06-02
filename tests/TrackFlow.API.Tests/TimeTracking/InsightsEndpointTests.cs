using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

[Collection("ApiTests")]
public sealed class InsightsEndpointTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public InsightsEndpointTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginedClientAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    // ── GET /api/v1/insights/today ───────────────────────────────────────────

    [Fact]
    public async Task GetToday_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .GetAsync(new Uri("/api/v1/insights/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetToday_UnknownTimeZone_Returns400()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri("/api/v1/insights/today?timeZone=Not%2FAReal_Zone", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetToday_NoEntries_ReturnsZeroTotalsWithUsdCurrency()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri("/api/v1/insights/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        body.GetProperty("totalSeconds").GetInt64().Should().Be(0);
        body.GetProperty("billableSeconds").GetInt64().Should().Be(0);
        body.GetProperty("billableRatio").GetDouble().Should().Be(0.0);
        body.GetProperty("activeTimerIncluded").GetBoolean().Should().BeFalse();
        body.GetProperty("currency").GetString().Should().Be("USD");
    }

    [Fact]
    public async Task GetToday_CrossUser_OtherUsersEntriesNotCounted()
    {
        var anon = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var clientA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);
        var clientB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // User A creates a time entry
        var payload = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 9, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            description = "work",
            isBillable  = false,
        };
        var create = await clientA.PostAsJsonAsync("/api/v1/time-entries", payload);
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        // User B queries insights — must see zero (isolation)
        var response = await clientB.GetAsync(
            new Uri("/api/v1/insights/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("totalSeconds").GetInt64().Should().Be(0);
    }

    [Fact]
    public async Task GetToday_WithRunningTimer_ActiveTimerIncludedIsTrue()
    {
        var client = await LoginedClientAsync();

        await client.PostAsJsonAsync("/api/v1/timer/start", new { });

        var response = await client.GetAsync(
            new Uri("/api/v1/insights/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("activeTimerIncluded").GetBoolean().Should().BeTrue();
        body.GetProperty("currency").GetString().Should().Be("USD");

        // Cleanup — ensure enough elapsed time for the stop to succeed
        await Task.Delay(1100);
        await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
    }
}
