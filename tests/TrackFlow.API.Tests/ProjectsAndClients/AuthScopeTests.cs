using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

/// <summary>
/// FR-051 auth-scope contract: every Spec 003 endpoint returns 401 when the token is missing,
/// and 404 (not 403) when accessing another user's resource.
/// </summary>
[Collection("ApiTests")]
public sealed class AuthScopeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private static readonly Guid AnyId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly TrackFlowApiFactory _factory;

    public AuthScopeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    // ── 401 endpoints ────────────────────────────────────────────────────────

    public static TheoryData<string, HttpMethod> UnauthenticatedEndpoints => new()
    {
        { "/api/v1/clients",                                                   HttpMethod.Get    },
        { "/api/v1/clients",                                                   HttpMethod.Post   },
        { $"/api/v1/clients/{AnyId}",                                          HttpMethod.Get    },
        { $"/api/v1/clients/{AnyId}",                                          HttpMethod.Patch  },
        { $"/api/v1/clients/{AnyId}/time-summary",                             HttpMethod.Get    },
        { $"/api/v1/clients/{AnyId}/projects",                                 HttpMethod.Get    },
        { $"/api/v1/clients/{AnyId}/projects",                                 HttpMethod.Post   },
        { $"/api/v1/projects/{AnyId}",                                         HttpMethod.Patch  },
        { $"/api/v1/projects/{AnyId}",                                         HttpMethod.Delete },
        { $"/api/v1/projects/{AnyId}/tasks",                                   HttpMethod.Post   },
        { $"/api/v1/tasks/{AnyId}",                                            HttpMethod.Patch  },
        { $"/api/v1/tasks/{AnyId}",                                            HttpMethod.Delete },
        { "/api/v1/user/preferences",                                          HttpMethod.Get    },
        { "/api/v1/user/preferences",                                          HttpMethod.Put    },
    };

    [Theory]
    [MemberData(nameof(UnauthenticatedEndpoints))]
    public async Task Endpoint_NoToken_Returns401(string path, HttpMethod method)
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (method == HttpMethod.Post || method == HttpMethod.Patch || method == HttpMethod.Put)
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            $"endpoint {method} {path} should reject requests with no token");
    }

    [Theory]
    [MemberData(nameof(UnauthenticatedEndpoints))]
    public async Task Endpoint_MalformedToken_Returns401(string path, HttpMethod method)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt-token");

        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (method == HttpMethod.Post || method == HttpMethod.Patch || method == HttpMethod.Put)
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            $"endpoint {method} {path} should reject malformed tokens");
    }

    // ── Cross-user 404 tests ─────────────────────────────────────────────────

    private static async Task<(string ClientId, string ProjectId, string TaskId)> SeedAsync(HttpClient http)
    {
        var resp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"AuthScope-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"as-{Guid.NewGuid():N}@test.invalid",
        });
        resp.EnsureSuccessStatusCode();
        var clientId = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        var today = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var projResp = await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"Proj-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = today,
            deadline = DateTimeOffset.UtcNow.AddDays(30).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        });
        projResp.EnsureSuccessStatusCode();
        var projectId = JsonSerializer.Deserialize<JsonElement>(await projResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        var taskResp = await http.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = $"Task-{Guid.NewGuid():N}",
            type = "category",
        });
        taskResp.EnsureSuccessStatusCode();
        var taskId = JsonSerializer.Deserialize<JsonElement>(await taskResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        return (clientId, projectId, taskId);
    }

    [Fact]
    public async Task Client_CrossUser_GetById_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();
        var (clientId, _, _) = await SeedAsync(httpA);

        var resp = await httpB.GetAsync(new Uri($"/api/v1/clients/{clientId}", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Client_CrossUser_Patch_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();
        var (clientId, _, _) = await SeedAsync(httpA);

        var resp = await httpB.PatchAsJsonAsync($"/api/v1/clients/{clientId}", new { name = "hacked" });
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Client_CrossUser_TimeSummary_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();
        var (clientId, _, _) = await SeedAsync(httpA);

        var resp = await httpB.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/time-summary", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Client_CrossUser_Projects_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();
        var (clientId, _, _) = await SeedAsync(httpA);

        var resp = await httpB.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/projects", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Task_CrossUser_Patch_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();
        var (_, _, taskId) = await SeedAsync(httpA);

        var resp = await httpB.PatchAsJsonAsync($"/api/v1/tasks/{taskId}", new { status = "done" });
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Task_CrossUser_Delete_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();
        var (_, _, taskId) = await SeedAsync(httpA);

        var resp = await httpB.DeleteAsync(new Uri($"/api/v1/tasks/{taskId}", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
