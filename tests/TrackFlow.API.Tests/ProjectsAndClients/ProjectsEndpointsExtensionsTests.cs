using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class ProjectsEndpointsExtensionsTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private static readonly string[] ValidPalette = ["violet", "amber", "emerald", "sky", "rose", "slate"];

    private readonly TrackFlowApiFactory _factory;

    public ProjectsEndpointsExtensionsTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static async Task<string> CreateClientAsync(HttpClient client)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"ProjTestClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "proj@test.invalid",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    private static string Today() =>
        DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string InDays(int days) =>
        DateTimeOffset.UtcNow.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static async Task<string> CreateProjectAsync(
        HttpClient client, string clientId, string? status = null)
    {
        var body = new Dictionary<string, object>
        {
            ["name"]       = $"Proj-{Guid.NewGuid():N}",
            ["budget"]     = new { type = "time", amount = 10m },
            ["hourlyRate"] = 0d,
            ["startDate"]  = Today(),
            ["deadline"]   = InDays(30),
        };
        if (status != null) body["status"] = status;

        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", body);
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var b = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return b.GetProperty("id").GetString()!;
    }

    // ── Create ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Create_ValidPayload_Returns201WithAutoColorAccent()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);

        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"AutoColor-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = Today(),
            deadline = InDays(30),
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.GetProperty("id").GetString().Should().NotBeNullOrEmpty();
        var color = body.GetProperty("colorAccent").GetString();
        color.Should().NotBeNullOrEmpty();
        ValidPalette.Should().Contain(color!);
    }

    [Fact]
    public async Task Create_BadBudgetAmount_Returns400WithBudgetAmountError()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);

        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = "BadBudget",
            budget = new { type = "time", amount = 0m },
            hourlyRate = 0d,
            startDate = Today(),
            deadline = InDays(30),
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("errors", out var errors).Should().BeTrue();
        // FluentValidation property path "Budget.Amount" → ToCamelCase → "budget.Amount"
        var hasBudgetAmountError = errors.EnumerateObject()
            .Any(p => p.Name.Equals("budget.Amount", StringComparison.OrdinalIgnoreCase));
        hasBudgetAmountError.Should().BeTrue("a budget amount validation error should be present");
    }

    [Fact]
    public async Task Create_DeadlineBeforeStartDate_Returns400WithDeadlineError()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);

        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = "BadDeadline",
            budget = new { type = "time", amount = 5m },
            hourlyRate = 0d,
            startDate = InDays(10),
            deadline = InDays(5),
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("errors", out var errors).Should().BeTrue();
        errors.TryGetProperty("deadline", out _).Should().BeTrue();
    }

    // ── List client projects (showArchived filter) ───────────────────────────

    [Fact]
    public async Task ListClientProjects_ShowArchivedFalse_ExcludesArchivedProject()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var activeId = await CreateProjectAsync(client, clientId, "active");
        await CreateProjectAsync(client, clientId, "archived");

        var resp = await client.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/projects?showArchived=false", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        var items = body.EnumerateArray().ToList();
        var statuses = items.Select(p => p.GetProperty("status").GetString()).ToList();
        statuses.Should().AllSatisfy(s => (s == "active" || s == "on-hold").Should().BeTrue());
        items.Should().Contain(p => p.GetProperty("id").GetString() == activeId);
    }

    [Fact]
    public async Task ListClientProjects_ShowArchivedTrue_IncludesArchivedProject()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var activeId   = await CreateProjectAsync(client, clientId, "active");
        var archivedId = await CreateProjectAsync(client, clientId, "archived");

        var resp = await client.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/projects?showArchived=true", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        var ids = body.EnumerateArray()
            .Select(p => p.GetProperty("id").GetString())
            .ToList();
        ids.Should().Contain(activeId);
        ids.Should().Contain(archivedId);
    }

    // ── PATCH ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateProject_ColorAccent_IsReflectedInResponse()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);

        var resp = await client.PatchAsJsonAsync($"/api/v1/projects/{projectId}", new
        {
            colorAccent = "sky",
        });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.GetProperty("colorAccent").GetString().Should().Be("sky");
    }

    [Fact]
    public async Task UpdateProject_StartDateWithTimeEntries_Returns400()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);

        // Log a time entry against this project
        var day = DateTimeOffset.UtcNow.Date;
        await client.PostAsJsonAsync("/api/v1/time-entries", new
        {
            startedAt   = new DateTimeOffset(day.Year, day.Month, day.Day, 9, 0, 0, TimeSpan.Zero),
            endedAt     = new DateTimeOffset(day.Year, day.Month, day.Day, 10, 0, 0, TimeSpan.Zero),
            description = "entry",
            isBillable  = false,
            projectId   = Guid.Parse(projectId),
        });

        var resp = await client.PatchAsJsonAsync($"/api/v1/projects/{projectId}", new
        {
            startDate = InDays(2),
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
