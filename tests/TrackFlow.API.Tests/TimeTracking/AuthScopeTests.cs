using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

/// <summary>
/// FR-032 auth-scope contract: every endpoint returns 401 when the token is missing or invalid,
/// and returns 404 (not 403 or a leak) when accessing another user's resource.
/// </summary>
[Collection("ApiTests")]
public sealed class AuthScopeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private static readonly string TodayUtc =
        DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private readonly TrackFlowApiFactory _factory;

    public AuthScopeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private static string GetCurrentMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var diff = (int)today.DayOfWeek - (int)DayOfWeek.Monday;
        if (diff < 0) diff += 7;
        return today.AddDays(-diff).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private async Task<HttpClient> LoginedClientAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    // ── 401 tests (no auth header) ──────────────────────────────────────────

    public static TheoryData<string, string, HttpMethod> UnauthenticatedEndpoints => new()
    {
        { "/api/v1/timer",                     "GET",    HttpMethod.Get    },
        { "/api/v1/timer/start",               "POST",   HttpMethod.Post   },
        { "/api/v1/timer/stop",                "POST",   HttpMethod.Post   },
        { $"/api/v1/time-entries?localDate={DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&timeZone=UTC",
                                               "GET",    HttpMethod.Get    },
        { "/api/v1/time-entries",              "POST",   HttpMethod.Post   },
        { "/api/v1/projects",                  "GET",    HttpMethod.Get    },
        { "/api/v1/clients/00000000-0000-0000-0000-000000000001/projects", "POST", HttpMethod.Post },
        { $"/api/v1/insights/today?timeZone=UTC",
                                               "GET",    HttpMethod.Get    },
        { $"/api/v1/gaps/today?timeZone=UTC",  "GET",    HttpMethod.Get    },
        { $"/api/v1/timesheet?weekStarting={GetCurrentMondayStatic()}&timeZone=UTC",
                                               "GET",    HttpMethod.Get    },
        { "/api/v1/timesheet/cell",            "PATCH",  HttpMethod.Patch  },
    };

    private static string GetCurrentMondayStatic()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var diff = (int)today.DayOfWeek - (int)DayOfWeek.Monday;
        if (diff < 0) diff += 7;
        return today.AddDays(-diff).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    [Theory]
    [MemberData(nameof(UnauthenticatedEndpoints))]
    public async Task Endpoint_NoToken_Returns401(string path, string _, HttpMethod method)
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (method == HttpMethod.Post || method == HttpMethod.Patch)
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            $"endpoint {method} {path} should reject requests with no token");
    }

    [Theory]
    [MemberData(nameof(UnauthenticatedEndpoints))]
    public async Task Endpoint_MalformedToken_Returns401(string path, string _, HttpMethod method)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt-token");

        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (method == HttpMethod.Post || method == HttpMethod.Patch)
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            $"endpoint {method} {path} should reject malformed tokens");
    }

    // ── Cross-user isolation tests ───────────────────────────────────────────

    [Fact]
    public async Task TimeEntry_CrossUser_OtherUserEntryNotAccessible()
    {
        var anon = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var clientA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);
        var clientB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // User A creates an entry
        var createResp = await clientA.PostAsJsonAsync("/api/v1/time-entries", new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 9, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 10, 0, 0, TimeSpan.Zero),
            description = "A's entry",
            isBillable  = false,
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(),
            Json);
        var entryId = body.GetProperty("id").GetString()!;

        // User B tries to PATCH (update) User A's entry → 404
        var patchResp = await clientB.PatchAsJsonAsync(
            $"/api/v1/time-entries/{entryId}", new { description = "hacked" });
        patchResp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // User B tries to DELETE User A's entry → 404
        var deleteResp = await clientB.DeleteAsync(
            new Uri($"/api/v1/time-entries/{entryId}", UriKind.Relative));
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Project_CrossUser_OtherUserProjectNotAccessible()
    {
        var anon = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var clientA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);
        var clientB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // User A creates a client then a project under it
        var clientCreateResp = await clientA.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"CrossUserClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "test@example.com",
        });
        clientCreateResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientBody = JsonSerializer.Deserialize<JsonElement>(await clientCreateResp.Content.ReadAsStringAsync(), Json);
        var ownClientId = clientBody.GetProperty("id").GetString()!;

        var today = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var createResp = await clientA.PostAsJsonAsync($"/api/v1/clients/{ownClientId}/projects", new
        {
            name = "A's Project",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = today,
            deadline = DateTimeOffset.UtcNow.AddDays(30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(),
            Json);
        var projectId = body.GetProperty("id").GetString()!;

        // User B cannot patch or delete User A's project
        var patchResp = await clientB.PatchAsJsonAsync(
            $"/api/v1/projects/{projectId}", new { name = "hacked" });
        patchResp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var deleteResp = await clientB.DeleteAsync(
            new Uri($"/api/v1/projects/{projectId}", UriKind.Relative));
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task TimeEntries_CrossUser_ListDoesNotLeakOtherUsersEntries()
    {
        var anon = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var clientA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);
        var clientB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // User A creates an entry
        await clientA.PostAsJsonAsync("/api/v1/time-entries", new
        {
            startedAt = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 7, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month,
                DateTimeOffset.UtcNow.Day, 8, 0, 0, TimeSpan.Zero),
            description = "secret", isBillable = false,
        });

        // User B's list is empty (doesn't see A's entry)
        var listResp = await clientB.GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=UTC", UriKind.Relative));
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var listBody = JsonSerializer.Deserialize<JsonElement>(
            await listResp.Content.ReadAsStringAsync(),
            Json);
        listBody.GetArrayLength().Should().Be(0);
    }
}
