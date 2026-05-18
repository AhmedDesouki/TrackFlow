using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

[Collection("ApiTests")]
public sealed class ContractShapeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private static readonly string TodayUtc =
        DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static readonly string MondayUtc = GetCurrentMonday();

    private readonly TrackFlowApiFactory _factory;

    public ContractShapeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private async Task<HttpClient> LoginedClientAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static string GetCurrentMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var diff = (int)today.DayOfWeek - (int)DayOfWeek.Monday;
        if (diff < 0) diff += 7;
        return today.AddDays(-diff).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static async Task<Guid> CreateProjectAsync(HttpClient client)
    {
        var clientResp = await client.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"Spec002Client-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "test@example.com",
        });
        clientResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientBody = JsonSerializer.Deserialize<JsonElement>(await clientResp.Content.ReadAsStringAsync(), Json);
        var clientId = clientBody.GetProperty("id").GetString()!;

        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"Proj-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            deadline = DateTimeOffset.UtcNow.AddDays(30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return Guid.Parse(body.GetProperty("id").GetString()!);
    }

    /// <summary>
    /// Checks that every expected key exists on the JSON element and that its
    /// value kind matches.  Nullable strings are allowed to be Null in the
    /// response even when String is expected.
    /// </summary>
    private static void AssertShape(JsonElement body, Dictionary<string, JsonValueKind> expected)
    {
        foreach (var (key, expectedKind) in expected)
        {
            body.TryGetProperty(key, out var prop)
                .Should().BeTrue(because: $"property '{key}' should exist");

            var isNullableString = expectedKind == JsonValueKind.String
                                   && prop.ValueKind == JsonValueKind.Null;

            if (!isNullableString)
            {
                prop.ValueKind.Should().Be(expectedKind,
                    because: $"property '{key}' should be {expectedKind}");
            }
        }
    }

    // ── GET /api/v1/timer → ActiveTimer shape ────────────────────────────────

    [Fact]
    public async Task GetTimer_ActiveTimer_MatchesShape()
    {
        var client = await LoginedClientAsync();

        // Seed: start a timer so GET returns an active timer body
        var startResp = await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        startResp.StatusCode.Should().BeOneOf(HttpStatusCode.Created, HttpStatusCode.OK);

        var response = await client.GetAsync(new Uri("/api/v1/timer", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]             = JsonValueKind.String,
            ["isRunning"]      = JsonValueKind.True,
            ["startedAt"]      = JsonValueKind.String,
            ["elapsedSeconds"] = JsonValueKind.Number,
            ["description"]    = JsonValueKind.String,
            ["project"]        = JsonValueKind.Null,   // no project seeded → nullable object
            ["isBillable"]     = JsonValueKind.False,
        });

        // Cleanup
        await Task.Delay(1100);
        await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
    }

    // ── GET /api/v1/time-entries → TimeEntry shape ───────────────────────────

    [Fact]
    public async Task ListTimeEntries_FirstElement_MatchesShape()
    {
        var client = await LoginedClientAsync();
        var now = DateTimeOffset.UtcNow;

        // Seed one entry
        var payload = new
        {
            startedAt   = new DateTimeOffset(now.Year, now.Month, now.Day, 9, 0, 0, TimeSpan.Zero),
            endedAt     = new DateTimeOffset(now.Year, now.Month, now.Day, 10, 0, 0, TimeSpan.Zero),
            description = "work",
            isBillable  = false,
        };
        var createResp = await client.PostAsJsonAsync("/api/v1/time-entries", payload);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await client.GetAsync(
            new Uri($"/api/v1/time-entries?localDate={TodayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().BeGreaterThan(0);

        AssertShape(body[0], new Dictionary<string, JsonValueKind>
        {
            ["id"]              = JsonValueKind.String,
            ["startedAt"]       = JsonValueKind.String,
            ["endedAt"]         = JsonValueKind.String,
            ["durationSeconds"] = JsonValueKind.Number,
            ["description"]     = JsonValueKind.String,
            ["project"]         = JsonValueKind.Null,   // nullable object
            ["isBillable"]      = JsonValueKind.False,
        });
    }

    // ── POST /api/v1/time-entries → TimeEntry shape ──────────────────────────

    [Fact]
    public async Task CreateTimeEntry_Response_MatchesShape()
    {
        var client = await LoginedClientAsync();
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            startedAt   = new DateTimeOffset(now.Year, now.Month, now.Day, 9, 0, 0, TimeSpan.Zero),
            endedAt     = new DateTimeOffset(now.Year, now.Month, now.Day, 10, 0, 0, TimeSpan.Zero),
            description = "work",
            isBillable  = false,
        };

        var response = await client.PostAsJsonAsync("/api/v1/time-entries", payload);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]              = JsonValueKind.String,
            ["startedAt"]       = JsonValueKind.String,
            ["endedAt"]         = JsonValueKind.String,
            ["durationSeconds"] = JsonValueKind.Number,
            ["description"]     = JsonValueKind.String,
            ["project"]         = JsonValueKind.Null,   // nullable object
            ["isBillable"]      = JsonValueKind.False,
        });
    }

    // ── POST /api/v1/timer/start → ActiveTimer shape ─────────────────────────

    [Fact]
    public async Task StartTimer_Response_MatchesShape()
    {
        var client = await LoginedClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Created, HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]             = JsonValueKind.String,
            ["isRunning"]      = JsonValueKind.True,
            ["startedAt"]      = JsonValueKind.String,
            ["elapsedSeconds"] = JsonValueKind.Number,
            ["description"]    = JsonValueKind.String,
            ["project"]        = JsonValueKind.Null,   // nullable object
            ["isBillable"]     = JsonValueKind.False,
        });

        // Cleanup
        await Task.Delay(1100);
        await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
    }

    // ── POST /api/v1/timer/stop → TimeEntry shape ────────────────────────────

    [Fact]
    public async Task StopTimer_Response_MatchesTimeEntryShape()
    {
        var client = await LoginedClientAsync();

        var startResp = await client.PostAsJsonAsync("/api/v1/timer/start", new { });
        startResp.StatusCode.Should().BeOneOf(HttpStatusCode.Created, HttpStatusCode.OK);

        await Task.Delay(1100);

        var response = await client.PostAsync(new Uri("/api/v1/timer/stop", UriKind.Relative), null);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]              = JsonValueKind.String,
            ["startedAt"]       = JsonValueKind.String,
            ["endedAt"]         = JsonValueKind.String,
            ["durationSeconds"] = JsonValueKind.Number,
            ["description"]     = JsonValueKind.String,
            ["project"]         = JsonValueKind.Null,   // nullable object
            ["isBillable"]      = JsonValueKind.False,
        });
    }

    // ── GET /api/v1/projects → ProjectOption shape ───────────────────────────

    [Fact]
    public async Task ListProjects_FirstElement_MatchesShape()
    {
        var client = await LoginedClientAsync();

        // Seed a project
        await CreateProjectAsync(client);

        var response = await client.GetAsync(new Uri("/api/v1/projects", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().BeGreaterThan(0);

        AssertShape(body[0], new Dictionary<string, JsonValueKind>
        {
            ["id"]    = JsonValueKind.String,
            ["name"]  = JsonValueKind.String,
            ["color"] = JsonValueKind.String,
            ["tasks"] = JsonValueKind.Array,
        });
    }

    // ── GET /api/v1/insights/today → InsightsSummary shape ───────────────────

    [Fact]
    public async Task GetInsightsToday_Response_MatchesShape()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri("/api/v1/insights/today?timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["date"]                 = JsonValueKind.String,
            ["totalSeconds"]         = JsonValueKind.Number,
            ["billableSeconds"]      = JsonValueKind.Number,
            ["nonBillableSeconds"]   = JsonValueKind.Number,
            ["billableRatio"]        = JsonValueKind.Number,
            ["estimatedEarnings"]    = JsonValueKind.Number,
            ["activeTimerIncluded"]  = JsonValueKind.False,
            ["currency"]             = JsonValueKind.String,
        });
    }

    // ── GET /api/v1/gaps/today → GapSuggestion shape ─────────────────────────

    [Fact]
    public async Task GetGapsToday_WithGap_FirstElementMatchesShape()
    {
        var client = await LoginedClientAsync();
        var now = DateTimeOffset.UtcNow;

        // Seed two entries with a large gap between them
        var entryA = new
        {
            startedAt   = new DateTimeOffset(now.Year, now.Month, now.Day, 7, 0, 0, TimeSpan.Zero),
            endedAt     = new DateTimeOffset(now.Year, now.Month, now.Day, 8, 0, 0, TimeSpan.Zero),
            description = "work",
            isBillable  = false,
        };
        var entryB = new
        {
            startedAt   = new DateTimeOffset(now.Year, now.Month, now.Day, 10, 0, 0, TimeSpan.Zero),
            endedAt     = new DateTimeOffset(now.Year, now.Month, now.Day, 11, 0, 0, TimeSpan.Zero),
            description = "work",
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

        // Only check the shape when at least one gap is returned
        if (body.GetArrayLength() > 0)
        {
            AssertShape(body[0], new Dictionary<string, JsonValueKind>
            {
                ["id"]              = JsonValueKind.String,
                ["durationSeconds"] = JsonValueKind.Number,
            });
        }
    }

    // ── GET /api/v1/timesheet → TimesheetWeek shape ──────────────────────────

    [Fact]
    public async Task GetTimesheet_Response_MatchesShape()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri($"/api/v1/timesheet?weekStarting={MondayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["weekStarting"] = JsonValueKind.String,
            ["days"]         = JsonValueKind.Array,
            ["rows"]         = JsonValueKind.Array,
        });
    }

    // ── PATCH /api/v1/timesheet/cell → UpdateTimesheetCellResponse shape ──────

    [Fact]
    public async Task PatchTimesheetCell_Response_MatchesShape()
    {
        var client = await LoginedClientAsync();
        var projectId = await CreateProjectAsync(client);

        var response = await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate  = MondayUtc,
            timeZone   = "UTC",
            hoursValue = 2.0,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);

        // newEntryId is nullable (String or Null)
        body.TryGetProperty("newEntryId", out var newEntryId)
            .Should().BeTrue(because: "property 'newEntryId' should exist");
        newEntryId.ValueKind.Should().BeOneOf(JsonValueKind.String, JsonValueKind.Null);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["hoursValue"]       = JsonValueKind.Number,
            ["replacedEntryIds"] = JsonValueKind.Array,
        });
    }
}
