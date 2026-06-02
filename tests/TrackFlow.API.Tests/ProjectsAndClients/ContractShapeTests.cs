using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class ContractShapeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public ContractShapeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private static string Today() =>
        DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string InDays(int days) =>
        DateTimeOffset.UtcNow.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<HttpClient> LoginAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static async Task<string> SeedClientAsync(HttpClient http)
    {
        var resp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"ShapeClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = $"shape-{Guid.NewGuid():N}@test.invalid",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    private static async Task<string> SeedProjectAsync(HttpClient http, string clientId)
    {
        var resp = await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"ShapeProj-{Guid.NewGuid():N}",
            budget = new { type = "money", amount = 1000m },
            hourlyRate = 100d,
            startDate = Today(),
            deadline = InDays(30),
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    private static async Task<string> SeedTaskAsync(HttpClient http, string projectId)
    {
        var resp = await http.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = $"ShapeTask-{Guid.NewGuid():N}",
            type = "category",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    private static void AssertShape(JsonElement body, Dictionary<string, JsonValueKind> expected)
    {
        foreach (var (key, expectedKind) in expected)
        {
            body.TryGetProperty(key, out var prop)
                .Should().BeTrue(because: $"property '{key}' should exist");

            var isNullable = expectedKind == JsonValueKind.String && prop.ValueKind == JsonValueKind.Null;
            if (!isNullable)
            {
                prop.ValueKind.Should().Be(expectedKind,
                    because: $"property '{key}' should be {expectedKind}");
            }
        }
    }

    // ── GET /api/v1/clients → ClientListItem ────────────────────────────────

    [Fact]
    public async Task ListClients_FirstElement_MatchesShape()
    {
        var http = await LoginAsync();
        await SeedClientAsync(http);

        var resp = await http.GetAsync(new Uri("/api/v1/clients", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().BeGreaterThan(0);

        AssertShape(body[0], new Dictionary<string, JsonValueKind>
        {
            ["id"]                 = JsonValueKind.String,
            ["name"]               = JsonValueKind.String,
            ["industry"]           = JsonValueKind.String,
            ["avatarColor"]        = JsonValueKind.String,
            ["activeProjectCount"] = JsonValueKind.Number,
            ["totalProjectCount"]  = JsonValueKind.Number,
        });
    }

    // ── POST /api/v1/clients → ClientWithStats ───────────────────────────────

    [Fact]
    public async Task CreateClient_Response_MatchesShape()
    {
        var http = await LoginAsync();

        var resp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"Shape-{Guid.NewGuid():N}",
            industry = "Technology",
            email = $"shape-{Guid.NewGuid():N}@test.invalid",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]          = JsonValueKind.String,
            ["name"]        = JsonValueKind.String,
            ["industry"]    = JsonValueKind.String,
            ["email"]       = JsonValueKind.String,
            ["phone"]       = JsonValueKind.String,    // nullable → allowed Null
            ["website"]     = JsonValueKind.String,    // nullable → allowed Null
            ["notes"]       = JsonValueKind.String,
            ["avatarColor"] = JsonValueKind.String,
            ["createdAt"]   = JsonValueKind.String,
            ["stats"]       = JsonValueKind.Object,
        });

        var stats = body.GetProperty("stats");
        AssertShape(stats, new Dictionary<string, JsonValueKind>
        {
            ["projectCountByStatus"] = JsonValueKind.Object,
            ["totalHours"]           = JsonValueKind.Number,
            ["totalAmount"]          = JsonValueKind.Number,
        });
    }

    // ── GET /api/v1/clients/{id} → ClientWithStats ───────────────────────────

    [Fact]
    public async Task GetClientById_Response_MatchesShape()
    {
        var http = await LoginAsync();
        var clientId = await SeedClientAsync(http);

        var resp = await http.GetAsync(new Uri($"/api/v1/clients/{clientId}", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]          = JsonValueKind.String,
            ["name"]        = JsonValueKind.String,
            ["industry"]    = JsonValueKind.String,
            ["email"]       = JsonValueKind.String,
            ["stats"]       = JsonValueKind.Object,
        });
    }

    // ── GET /api/v1/clients/{id}/time-summary → ClientTimeSummary ───────────

    [Fact]
    public async Task GetClientTimeSummary_Response_MatchesShape()
    {
        var http = await LoginAsync();
        var clientId = await SeedClientAsync(http);

        var resp = await http.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/time-summary", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["totalHours"]       = JsonValueKind.Number,
            ["billableHours"]    = JsonValueKind.Number,
            ["nonBillableHours"] = JsonValueKind.Number,
            ["totalAmount"]      = JsonValueKind.Number,
            ["byProject"]        = JsonValueKind.Array,
        });
    }

    // ── GET /api/v1/clients/{id}/projects → ApiProject array ────────────────

    [Fact]
    public async Task ListClientProjects_FirstElement_MatchesShape()
    {
        var http = await LoginAsync();
        var clientId = await SeedClientAsync(http);
        await SeedProjectAsync(http, clientId);

        var resp = await http.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/projects", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.GetArrayLength().Should().BeGreaterThan(0);

        AssertShape(body[0], new Dictionary<string, JsonValueKind>
        {
            ["id"]           = JsonValueKind.String,
            ["name"]         = JsonValueKind.String,
            ["status"]       = JsonValueKind.String,
            ["colorAccent"]  = JsonValueKind.String,
            ["budget"]       = JsonValueKind.Object,
            ["hourlyRate"]   = JsonValueKind.Number,
            ["startDate"]    = JsonValueKind.String,
            ["deadline"]     = JsonValueKind.String,
            ["teamMembers"]  = JsonValueKind.Array,
            ["tasks"]        = JsonValueKind.Array,
            ["loggedHours"]  = JsonValueKind.Number,
            ["loggedAmount"] = JsonValueKind.Number,
            ["health"]       = JsonValueKind.Object,
        });
    }

    // ── POST /api/v1/clients/{id}/projects → ApiProject ─────────────────────

    [Fact]
    public async Task CreateProject_Response_MatchesShape()
    {
        var http = await LoginAsync();
        var clientId = await SeedClientAsync(http);

        var resp = await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"Shape-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 40m },
            hourlyRate = 0d,
            startDate = Today(),
            deadline = InDays(30),
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]           = JsonValueKind.String,
            ["name"]         = JsonValueKind.String,
            ["status"]       = JsonValueKind.String,
            ["colorAccent"]  = JsonValueKind.String,
            ["budget"]       = JsonValueKind.Object,
            ["hourlyRate"]   = JsonValueKind.Number,
            ["startDate"]    = JsonValueKind.String,
            ["deadline"]     = JsonValueKind.String,
            ["teamMembers"]  = JsonValueKind.Array,
            ["tasks"]        = JsonValueKind.Array,
            ["loggedHours"]  = JsonValueKind.Number,
            ["loggedAmount"] = JsonValueKind.Number,
            ["health"]       = JsonValueKind.Object,
        });
    }

    // ── POST /api/v1/projects/{id}/tasks → TaskDto ───────────────────────────

    [Fact]
    public async Task CreateTask_Response_MatchesShape()
    {
        var http = await LoginAsync();
        var clientId = await SeedClientAsync(http);
        var projectId = await SeedProjectAsync(http, clientId);

        var resp = await http.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = $"ShapeTask-{Guid.NewGuid():N}",
            type = "deliverable",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]          = JsonValueKind.String,
            ["projectId"]   = JsonValueKind.String,
            ["name"]        = JsonValueKind.String,
            ["type"]        = JsonValueKind.String,
            ["status"]      = JsonValueKind.String,
            ["assignee"]    = JsonValueKind.String,  // nullable → allowed Null
            ["loggedHours"] = JsonValueKind.Number,
            ["dueDate"]     = JsonValueKind.String,  // nullable → allowed Null
        });

        // billable is a boolean; exact value depends on project's hourly rate
        body.TryGetProperty("billable", out var billable).Should().BeTrue();
        billable.ValueKind.Should().BeOneOf(JsonValueKind.True, JsonValueKind.False);

        // estimatedHours is nullable (Number or Null)
        body.TryGetProperty("estimatedHours", out var estHours).Should().BeTrue();
        estHours.ValueKind.Should().BeOneOf(JsonValueKind.Number, JsonValueKind.Null);
    }

    // ── PATCH /api/v1/tasks/{id} → TaskDto ──────────────────────────────────

    [Fact]
    public async Task UpdateTask_Response_MatchesShape()
    {
        var http = await LoginAsync();
        var clientId = await SeedClientAsync(http);
        var projectId = await SeedProjectAsync(http, clientId);
        var taskId = await SeedTaskAsync(http, projectId);

        var resp = await http.PatchAsJsonAsync($"/api/v1/tasks/{taskId}", new
        {
            status = "in-progress",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        AssertShape(body, new Dictionary<string, JsonValueKind>
        {
            ["id"]          = JsonValueKind.String,
            ["projectId"]   = JsonValueKind.String,
            ["name"]        = JsonValueKind.String,
            ["type"]        = JsonValueKind.String,
            ["status"]      = JsonValueKind.String,
            ["loggedHours"] = JsonValueKind.Number,
        });

        body.TryGetProperty("billable", out var billable2).Should().BeTrue();
        billable2.ValueKind.Should().BeOneOf(JsonValueKind.True, JsonValueKind.False);
    }

    // ── GET /api/v1/user/preferences → UserPreferences ──────────────────────

    [Fact]
    public async Task GetUserPreferences_Response_MatchesShape()
    {
        var http = await LoginAsync();

        var resp = await http.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        body.TryGetProperty("lastSelectedClientId", out var lastId)
            .Should().BeTrue(because: "property 'lastSelectedClientId' should exist");
        lastId.ValueKind.Should().BeOneOf(JsonValueKind.String, JsonValueKind.Null);
    }
}
