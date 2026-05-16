using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

[Collection("ApiTests")]
public sealed class TimeEntryEndpointsTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    // Today in UTC used for test entries
    private static readonly string TodayUtc = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private readonly TrackFlowApiFactory _factory;

    public TimeEntryEndpointsTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginedClientAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static object MakeEntryPayload(int startHour = 9, int endHour = 10) => new
    {
        startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                        DateTimeOffset.UtcNow.Day, startHour, 0, 0, TimeSpan.Zero),
        endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                        DateTimeOffset.UtcNow.Day, endHour,   0, 0, TimeSpan.Zero),
        description = "test",
        isBillable  = false,
    };

    // ── GET /api/v1/time-entries ─────────────────────────────────────────────

    [Fact]
    public async Task List_NoEntries_Returns200WithEmptyArray()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task List_AfterCreatingEntry_ReturnsIt()
    {
        var client = await LoginedClientAsync();

        var create = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload());
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await client.GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().BeGreaterThan(0);
        body[0].TryGetProperty("id", out _).Should().BeTrue();
    }

    [Fact]
    public async Task List_CrossUser_OtherUsersEntriesNotVisible()
    {
        var anon = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var clientA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);
        var clientB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // A creates an entry
        var create = await clientA.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(7, 8));
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        // B lists — should see nothing
        var response = await clientB.GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task List_MalformedLocalDate_Returns400()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri("/api/v1/time-entries?localDate=not-a-date&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_UnknownTimeZone_Returns400()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=Not%2FAReal_Zone", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
