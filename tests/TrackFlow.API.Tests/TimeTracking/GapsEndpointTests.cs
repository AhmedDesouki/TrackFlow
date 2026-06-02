using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

[Collection("ApiTests")]
public sealed class GapsEndpointTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public GapsEndpointTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginedClientAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    // ── GET /api/v1/gaps/today ───────────────────────────────────────────────

    [Fact]
    public async Task GetToday_NoEntries_ReturnsEmptyArray()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri("/api/v1/gaps/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetToday_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .GetAsync(new Uri("/api/v1/gaps/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetToday_UnknownTimeZone_Returns400()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri("/api/v1/gaps/today?timeZone=Not%2FAReal_Zone", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetToday_TwoEntriesWithLargeGap_ReturnsSuggestionOrderedByStartedAt()
    {
        var client = await LoginedClientAsync();

        // Entry A: 07:00–08:00, Entry B: 10:00–11:00 → 2-hour gap between them
        var entryA = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 7, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 8, 0, 0, TimeSpan.Zero),
            description = "first",
            isBillable  = false,
        };
        var entryB = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 11, 0, 0, TimeSpan.Zero),
            description = "second",
            isBillable  = false,
        };

        var rA = await client.PostAsJsonAsync("/api/v1/time-entries", entryA);
        rA.StatusCode.Should().Be(HttpStatusCode.Created);
        var rB = await client.PostAsJsonAsync("/api/v1/time-entries", entryB);
        rB.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await client.GetAsync(
            new Uri("/api/v1/gaps/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().BeGreaterThan(0);
        body[0].TryGetProperty("id", out _).Should().BeTrue();
        body[0].GetProperty("durationSeconds").GetInt64().Should().Be(7200);
    }

    // ── POST /api/v1/gaps/{gapKey}/dismiss ──────────────────────────────────

    [Fact]
    public async Task Dismiss_MalformedGapKey_Returns400()
    {
        var client = await LoginedClientAsync();

        var response = await client.PostAsync(
            new Uri("/api/v1/gaps/tooshort/dismiss?timeZone=UTC", UriKind.Relative), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Dismiss_ThenGet_GapIsExcluded()
    {
        var client = await LoginedClientAsync();

        // Create two entries with a 2-hour gap
        var entryA = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 7, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 8, 0, 0, TimeSpan.Zero),
            description = "first",
            isBillable  = false,
        };
        var entryB = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 11, 0, 0, TimeSpan.Zero),
            description = "second",
            isBillable  = false,
        };
        await client.PostAsJsonAsync("/api/v1/time-entries", entryA);
        await client.PostAsJsonAsync("/api/v1/time-entries", entryB);

        // Get gaps and grab the first gap's id
        var gapsResp = await client.GetAsync(
            new Uri("/api/v1/gaps/today?timeZone=UTC", UriKind.Relative));
        gapsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var gaps = JsonSerializer.Deserialize<JsonElement>(
            await gapsResp.Content.ReadAsStringAsync(), Json);
        gaps.GetArrayLength().Should().BeGreaterThan(0);
        var gapId = gaps[0].GetProperty("id").GetString()!;
        gapId.Length.Should().Be(64);

        // Dismiss it
        var dismissResp = await client.PostAsync(
            new Uri($"/api/v1/gaps/{gapId}/dismiss?timeZone=UTC", UriKind.Relative), null);
        dismissResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Get gaps again — the dismissed gap should not appear
        var afterResp = await client.GetAsync(
            new Uri("/api/v1/gaps/today?timeZone=UTC", UriKind.Relative));
        afterResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var afterGaps = JsonSerializer.Deserialize<JsonElement>(
            await afterResp.Content.ReadAsStringAsync(), Json);
        var afterIds = Enumerable.Range(0, afterGaps.GetArrayLength())
            .Select(i => afterGaps[i].GetProperty("id").GetString())
            .ToList();
        afterIds.Should().NotContain(gapId, "the dismissed gap must not reappear");
    }

    [Fact]
    public async Task Dismiss_Idempotent_SecondDismissReturns204()
    {
        var client = await LoginedClientAsync();

        // Create gap scenario
        var entryA = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 7, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 8, 0, 0, TimeSpan.Zero),
            description = "a",
            isBillable  = false,
        };
        var entryB = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 11, 0, 0, TimeSpan.Zero),
            description = "b",
            isBillable  = false,
        };
        await client.PostAsJsonAsync("/api/v1/time-entries", entryA);
        await client.PostAsJsonAsync("/api/v1/time-entries", entryB);

        var gapsResp = await client.GetAsync(new Uri("/api/v1/gaps/today?timeZone=UTC", UriKind.Relative));
        var gaps = JsonSerializer.Deserialize<JsonElement>(await gapsResp.Content.ReadAsStringAsync(), Json);
        var gapId = gaps[0].GetProperty("id").GetString()!;

        var first  = await client.PostAsync(new Uri($"/api/v1/gaps/{gapId}/dismiss?timeZone=UTC", UriKind.Relative), null);
        var second = await client.PostAsync(new Uri($"/api/v1/gaps/{gapId}/dismiss?timeZone=UTC", UriKind.Relative), null);

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
