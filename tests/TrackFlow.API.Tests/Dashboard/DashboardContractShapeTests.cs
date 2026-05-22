using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.Dashboard;

/// <summary>
/// Constitution V gate: verifies the GET /api/v1/dashboard response exactly matches
/// the TypeScript types.ts contract (product-plan/sections/dashboard/types.ts).
/// </summary>
[Collection("ApiTests")]
public sealed class DashboardContractShapeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public DashboardContractShapeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static void AssertShape(JsonElement body, Dictionary<string, JsonValueKind> expected)
    {
        foreach (var (key, expectedKind) in expected)
        {
            body.TryGetProperty(key, out var prop)
                .Should().BeTrue(because: $"property '{key}' should exist");

            // nullable fields may be Null even though they map to a string/object kind
            var isNullable = prop.ValueKind == JsonValueKind.Null;
            if (!isNullable)
            {
                prop.ValueKind.Should().Be(expectedKind,
                    because: $"property '{key}' should be {expectedKind}");
            }
        }
    }

    [Fact]
    public async Task Get_EmptyWorkspace_TopLevelShapeIsCorrect()
    {
        var http = await LoginAsync();
        var resp = await http.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        // Exactly five top-level regions
        var topKeys = body.EnumerateObject().Select(p => p.Name).ToList();
        topKeys.Should().BeEquivalentTo(
            ["activeTimer", "daySummary", "weekSummary", "activeProjects", "recentActivity"],
            "no extra top-level fields are allowed");

        // activeTimer: null when idle
        body.GetProperty("activeTimer").ValueKind.Should().Be(JsonValueKind.Null);

        // daySummary shape
        AssertShape(body.GetProperty("daySummary"), new Dictionary<string, JsonValueKind>
        {
            ["date"]               = JsonValueKind.String,
            ["totalSeconds"]       = JsonValueKind.Number,
            ["billableSeconds"]    = JsonValueKind.Number,
            ["nonBillableSeconds"] = JsonValueKind.Number,
            ["estimatedEarnings"]  = JsonValueKind.Number,
            ["goalPercent"]        = JsonValueKind.Number,
        });

        // weekSummary shape
        var weekSummary = body.GetProperty("weekSummary");
        AssertShape(weekSummary, new Dictionary<string, JsonValueKind>
        {
            ["weekStart"]          = JsonValueKind.String,
            ["weekEnd"]            = JsonValueKind.String,
            ["totalSeconds"]       = JsonValueKind.Number,
            ["billableSeconds"]    = JsonValueKind.Number,
            ["nonBillableSeconds"] = JsonValueKind.Number,
            ["estimatedEarnings"]  = JsonValueKind.Number,
            ["dailyBreakdown"]     = JsonValueKind.Array,
        });

        // weekSummary.dailyBreakdown: exactly 7 items
        var breakdown = weekSummary.GetProperty("dailyBreakdown").EnumerateArray().ToList();
        breakdown.Should().HaveCount(7, "exactly Mon–Sun breakdown required");
        foreach (var day in breakdown)
        {
            AssertShape(day, new Dictionary<string, JsonValueKind>
            {
                ["date"]           = JsonValueKind.String,
                ["totalSeconds"]   = JsonValueKind.Number,
                ["billableSeconds"] = JsonValueKind.Number,
            });
        }

        // activeProjects: empty array for fresh user
        body.GetProperty("activeProjects").GetArrayLength().Should().Be(0);

        // recentActivity: empty array
        body.GetProperty("recentActivity").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Get_WithActiveTimer_ActiveTimerShapeIsCorrect()
    {
        var http = await LoginAsync();

        // Start a timer
        var startResp = await http.PostAsJsonAsync("/api/v1/timer/start", new { description = "shape-test" });
        startResp.EnsureSuccessStatusCode();

        var resp = await http.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        var timer = body.GetProperty("activeTimer");
        timer.ValueKind.Should().NotBe(JsonValueKind.Null);

        AssertShape(timer, new Dictionary<string, JsonValueKind>
        {
            ["id"]             = JsonValueKind.String,
            ["projectId"]      = JsonValueKind.String,   // nullable → null is ok
            ["projectName"]    = JsonValueKind.String,   // nullable
            ["clientName"]     = JsonValueKind.String,   // nullable
            ["description"]    = JsonValueKind.String,
            ["startedAt"]      = JsonValueKind.String,
            ["elapsedSeconds"] = JsonValueKind.Number,
            ["billable"]       = JsonValueKind.False,    // false for non-billable
            ["hourlyRate"]     = JsonValueKind.Number,
        });

        // billable must be a boolean
        timer.GetProperty("billable").ValueKind.Should()
            .BeOneOf(JsonValueKind.True, JsonValueKind.False);
    }

    [Fact]
    public async Task Get_WithActiveProject_ActiveProjectShapeIsCorrect()
    {
        var http = await LoginAsync();

        // Seed a project via API
        var clientResp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"ShapeCl-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"shape-{Guid.NewGuid():N}@test.invalid",
        });
        clientResp.EnsureSuccessStatusCode();
        var clientBody = JsonSerializer.Deserialize<JsonElement>(
            await clientResp.Content.ReadAsStringAsync(), Json);
        var clientId = clientBody.GetProperty("id").GetString()!;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var projResp = await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"ShapeProj-{Guid.NewGuid():N}",
            budget = new { type = "money", amount = 5000 },
            hourlyRate = 100,
            startDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            deadline = today.AddDays(30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        });
        projResp.EnsureSuccessStatusCode();

        var resp = await http.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        var projects = body.GetProperty("activeProjects").EnumerateArray().ToList();
        projects.Should().NotBeEmpty();

        var proj = projects[0];
        AssertShape(proj, new Dictionary<string, JsonValueKind>
        {
            ["id"]            = JsonValueKind.String,
            ["name"]          = JsonValueKind.String,
            ["clientName"]    = JsonValueKind.String,
            ["status"]        = JsonValueKind.String,
            ["budget"]        = JsonValueKind.Object,
            ["hourlyRate"]    = JsonValueKind.Number,
            ["loggedHours"]   = JsonValueKind.Number,
            ["loggedAmount"]  = JsonValueKind.Number,
            ["billableHours"] = JsonValueKind.Number,
            ["deadline"]      = JsonValueKind.String,
            ["teamMembers"]   = JsonValueKind.Array,
            ["health"]        = JsonValueKind.Object,
            ["colorAccent"]   = JsonValueKind.String,
        });

        // budget nested shape
        AssertShape(proj.GetProperty("budget"), new Dictionary<string, JsonValueKind>
        {
            ["type"]   = JsonValueKind.String,
            ["amount"] = JsonValueKind.Number,
        });

        // health nested shape
        AssertShape(proj.GetProperty("health"), new Dictionary<string, JsonValueKind>
        {
            ["burnPercent"]       = JsonValueKind.Number,
            ["isOverBudget"]      = JsonValueKind.False,
            ["daysUntilDeadline"] = JsonValueKind.Number,
        });
        proj.GetProperty("health").GetProperty("isOverBudget").ValueKind
            .Should().BeOneOf(JsonValueKind.True, JsonValueKind.False);
    }
}
