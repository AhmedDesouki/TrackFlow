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

    // ── POST /api/v1/time-entries ────────────────────────────────────────────

    [Fact]
    public async Task Create_HappyPath_Returns201WithDto()
    {
        var client = await LoginedClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(9, 10));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("id", out _).Should().BeTrue();
        body.GetProperty("durationSeconds").GetInt64().Should().Be(3600);
    }

    [Fact]
    public async Task Create_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Create_InvalidInterval_Returns400()
    {
        var client = await LoginedClientAsync();

        // endedAt == startedAt → rejected by FluentValidation before reaching domain
        var payload = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            description = "bad interval",
            isBillable  = false,
        };
        var response = await client.PostAsJsonAsync("/api/v1/time-entries", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_BillableWithoutRate_Returns400()
    {
        var client = await LoginedClientAsync();

        var payload = new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 9, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            description = "billable no rate",
            isBillable  = true,
        };
        var response = await client.PostAsJsonAsync("/api/v1/time-entries", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_OverlappingEntry_Returns409()
    {
        var client = await LoginedClientAsync();

        var first = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(9, 10));
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        // 9:00–11:00 overlaps the existing 9:00–10:00 entry
        var response = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(9, 11));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_OverlappingTimer_Returns409()
    {
        var client = await LoginedClientAsync();
        await client.PostAsJsonAsync("/api/v1/timer/start", new { });

        // Entry whose window spans the timer's start time
        var now = DateTimeOffset.UtcNow;
        var payload = new
        {
            startedAt = now.AddHours(-1),
            endedAt   = now.AddMinutes(30),
            description = "spans timer",
            isBillable  = false,
        };
        var response = await client.PostAsJsonAsync("/api/v1/time-entries", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Cleanup
        await Task.Delay(1100);
        await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
    }

    // ── PATCH /api/v1/time-entries/{id} ─────────────────────────────────────

    [Fact]
    public async Task Update_HappyPath_Returns200WithUpdatedDescription()
    {
        var client = await LoginedClientAsync();

        var create = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(9, 10));
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = JsonSerializer.Deserialize<JsonElement>(
            await create.Content.ReadAsStringAsync(), Json).GetProperty("id").GetString();

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/time-entries/{id}", new { description = "updated" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("description").GetString().Should().Be("updated");
    }

    [Fact]
    public async Task Update_NotFound_Returns404()
    {
        var client = await LoginedClientAsync();

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/time-entries/{Guid.NewGuid()}", new { description = "x" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .PatchAsJsonAsync($"/api/v1/time-entries/{Guid.NewGuid()}", new { description = "x" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Update_OverlappingInterval_Returns409()
    {
        var client = await LoginedClientAsync();

        // Entry A: 9:00–10:00
        var createA = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(9, 10));
        createA.StatusCode.Should().Be(HttpStatusCode.Created);

        // Entry B: 11:00–12:00
        var createB = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(11, 12));
        createB.StatusCode.Should().Be(HttpStatusCode.Created);
        var idB = JsonSerializer.Deserialize<JsonElement>(
            await createB.Content.ReadAsStringAsync(), Json).GetProperty("id").GetString();

        // Move entry B to 9:30–10:30 → overlaps entry A
        var now = DateTimeOffset.UtcNow;
        var response = await client.PatchAsJsonAsync(
            $"/api/v1/time-entries/{idB}",
            new
            {
                startedAt = new DateTimeOffset(now.Year, now.Month, now.Day, 9, 30, 0, TimeSpan.Zero),
                endedAt   = new DateTimeOffset(now.Year, now.Month, now.Day, 10, 30, 0, TimeSpan.Zero),
            });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ── DELETE /api/v1/time-entries/{id} ────────────────────────────────────

    [Fact]
    public async Task Delete_HappyPath_Returns204()
    {
        var client = await LoginedClientAsync();

        var create = await client.PostAsJsonAsync("/api/v1/time-entries", MakeEntryPayload(9, 10));
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = JsonSerializer.Deserialize<JsonElement>(
            await create.Content.ReadAsStringAsync(), Json).GetProperty("id").GetString();

        var response = await client.DeleteAsync(
            new Uri($"/api/v1/time-entries/{id}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_NotFound_Returns404()
    {
        var client = await LoginedClientAsync();

        var response = await client.DeleteAsync(
            new Uri($"/api/v1/time-entries/{Guid.NewGuid()}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .DeleteAsync(new Uri($"/api/v1/time-entries/{Guid.NewGuid()}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
