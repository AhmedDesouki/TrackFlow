using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class ProjectTasksEndpointsExtensionsTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public ProjectTasksEndpointsExtensionsTests(TrackFlowApiFactory factory)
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
            name = $"TaskTestClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "tasks@test.invalid",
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
        HttpClient client, string clientId, IEnumerable<string>? teamMembers = null)
    {
        var body = new Dictionary<string, object>
        {
            ["name"]       = $"TaskTestProj-{Guid.NewGuid():N}",
            ["budget"]     = new { type = "time", amount = 10m },
            ["hourlyRate"] = 0d,
            ["startDate"]  = Today(),
            ["deadline"]   = InDays(30),
        };
        if (teamMembers != null) body["teamMembers"] = teamMembers.ToArray();

        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", body);
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var b = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return b.GetProperty("id").GetString()!;
    }

    private static async Task<string> CreateTaskAsync(HttpClient client, string projectId, string? name = null)
    {
        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = name ?? $"Task-{Guid.NewGuid():N}",
            type = "category",
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var b = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return b.GetProperty("id").GetString()!;
    }

    // ── Create: happy path ───────────────────────────────────────────────────

    [Fact]
    public async Task Create_ValidPayload_Returns201WithLocationHeader()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);

        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = $"MyTask-{Guid.NewGuid():N}",
            type = "deliverable",
            billable = false,
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        resp.Headers.Location.Should().NotBeNull();

        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.GetProperty("id").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("type").GetString().Should().Be("deliverable");
        body.GetProperty("status").GetString().Should().Be("open");
        body.GetProperty("billable").GetBoolean().Should().BeFalse();
    }

    // ── Create: 400 branches ─────────────────────────────────────────────────

    [Fact]
    public async Task Create_EmptyName_Returns400WithNameError()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);

        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = "",
            type = "category",
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json)
            .GetProperty("errors");
        errors.TryGetProperty("name", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Create_InvalidType_Returns400WithTypeError()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);

        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = "SomeTask",
            type = "invalid-type",
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json)
            .GetProperty("errors");
        errors.TryGetProperty("type", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Create_AssigneeNotInTeam_Returns400WithAssigneeError()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId, ["Marcus"]);

        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = "AssigneeTask",
            type = "category",
            assignee = "Sarah",
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json)
            .GetProperty("errors");
        errors.TryGetProperty("assignee", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Create_DueDateBeforeProjectStart_Returns400()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);

        var past = DateTimeOffset.UtcNow.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = "DueDateTask",
            type = "category",
            dueDate = past,
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── Create: 404 cross-user ───────────────────────────────────────────────

    [Fact]
    public async Task Create_UnknownProject_Returns404()
    {
        var client = await LoginAsync();
        var unknownProjectId = Guid.NewGuid();

        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{unknownProjectId}/tasks", new
        {
            name = "Ghost",
            type = "category",
        });

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── Create: 409 name collision ───────────────────────────────────────────

    [Fact]
    public async Task Create_DuplicateName_Returns409()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);
        var taskName = $"DupTask-{Guid.NewGuid():N}";
        await CreateTaskAsync(client, projectId, taskName);

        var resp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = taskName,
            type = "category",
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ── Update: happy path (Q2 free transitions) ────────────────────────────

    [Fact]
    public async Task Update_StatusDoneThenOpen_BothReturn200()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);
        var taskId = await CreateTaskAsync(client, projectId);

        // open → done
        var r1 = await client.PatchAsJsonAsync($"/api/v1/tasks/{taskId}", new { status = "done" });
        r1.StatusCode.Should().Be(HttpStatusCode.OK);
        var b1 = JsonSerializer.Deserialize<JsonElement>(await r1.Content.ReadAsStringAsync(), Json);
        b1.GetProperty("status").GetString().Should().Be("done");

        // done → open (Q2: free reverse)
        var r2 = await client.PatchAsJsonAsync($"/api/v1/tasks/{taskId}", new { status = "open" });
        r2.StatusCode.Should().Be(HttpStatusCode.OK);
        var b2 = JsonSerializer.Deserialize<JsonElement>(await r2.Content.ReadAsStringAsync(), Json);
        b2.GetProperty("status").GetString().Should().Be("open");
    }

    // ── Update: 400 branches ─────────────────────────────────────────────────

    [Fact]
    public async Task Update_AssigneeNotInTeam_Returns400WithAssigneeError()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId, ["Marcus"]);
        var taskId = await CreateTaskAsync(client, projectId);

        var resp = await client.PatchAsJsonAsync($"/api/v1/tasks/{taskId}", new { assignee = "Sarah" });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json)
            .GetProperty("errors");
        errors.TryGetProperty("assignee", out _).Should().BeTrue();
    }

    // ── Update: 404 cross-user ───────────────────────────────────────────────

    [Fact]
    public async Task Update_UnknownTask_Returns404()
    {
        var client = await LoginAsync();
        var unknownTaskId = Guid.NewGuid();

        var resp = await client.PatchAsJsonAsync($"/api/v1/tasks/{unknownTaskId}", new { status = "done" });

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── Update: 409 rename collision ─────────────────────────────────────────

    [Fact]
    public async Task Update_RenameToExistingName_Returns409()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);
        var existingName = $"Existing-{Guid.NewGuid():N}";
        await CreateTaskAsync(client, projectId, existingName);
        var taskId = await CreateTaskAsync(client, projectId);

        var resp = await client.PatchAsJsonAsync($"/api/v1/tasks/{taskId}", new { name = existingName });

        resp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ── Delete: happy path ───────────────────────────────────────────────────

    [Fact]
    public async Task Delete_ExistingTask_Returns204()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client);
        var projectId = await CreateProjectAsync(client, clientId);
        var taskId = await CreateTaskAsync(client, projectId);

        var resp = await client.DeleteAsync(new Uri($"/api/v1/tasks/{taskId}", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ── Delete: 404 cross-user ───────────────────────────────────────────────

    [Fact]
    public async Task Delete_UnknownTask_Returns404()
    {
        var client = await LoginAsync();

        var resp = await client.DeleteAsync(new Uri($"/api/v1/tasks/{Guid.NewGuid()}", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
