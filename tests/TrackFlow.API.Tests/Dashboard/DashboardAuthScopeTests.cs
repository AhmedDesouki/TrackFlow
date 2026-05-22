using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.Dashboard;

[Collection("ApiTests")]
public sealed class DashboardAuthScopeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public DashboardAuthScopeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_Unauthenticated_Returns401()
    {
        var anon = _factory.CreateClient();
        var resp = await anon.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Get_UserA_DoesNotSeeUserBData()
    {
        var anonA = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anonA);
        var httpA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);

        var anonB = _factory.CreateClient();
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anonB);
        var httpB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // User B starts a timer
        var timerResp = await httpB.PostAsJsonAsync("/api/v1/timer/start", new
        {
            description = "UserB-secret-timer",
        });
        timerResp.EnsureSuccessStatusCode();

        // User A's dashboard should not contain B's timer data
        var respA = await httpA.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        respA.StatusCode.Should().Be(HttpStatusCode.OK);
        var bodyA = JsonSerializer.Deserialize<JsonElement>(await respA.Content.ReadAsStringAsync(), Json);

        bodyA.GetProperty("activeTimer").ValueKind.Should().Be(JsonValueKind.Null);

        // User B's dashboard should see their own timer
        var respB = await httpB.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        respB.StatusCode.Should().Be(HttpStatusCode.OK);
        var bodyB = JsonSerializer.Deserialize<JsonElement>(await respB.Content.ReadAsStringAsync(), Json);
        bodyB.GetProperty("activeTimer").ValueKind.Should().NotBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Get_UserA_DoesNotSeeUserBProjects()
    {
        var anonA = _factory.CreateClient();
        var tokenA = await TimeTrackingTestHelper.CreateAndLoginAsync(anonA);
        var httpA = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenA);

        var anonB = _factory.CreateClient();
        var tokenB = await TimeTrackingTestHelper.CreateAndLoginAsync(anonB);
        var httpB = TimeTrackingTestHelper.AuthorizedClient(_factory, tokenB);

        // User B creates a client and project
        var clientResp = await httpB.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SecretClient-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"secret-{Guid.NewGuid():N}@test.invalid",
        });
        clientResp.EnsureSuccessStatusCode();
        var clientBody = JsonSerializer.Deserialize<JsonElement>(
            await clientResp.Content.ReadAsStringAsync(), Json);
        var clientId = clientBody.GetProperty("id").GetString()!;
        var secretProjectName = $"SecretProj-{Guid.NewGuid():N}";

        var projectResp = await httpB.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = secretProjectName,
            budget = new { type = "time", amount = 40 },
            hourlyRate = 0,
            startDate = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            deadline = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        });
        projectResp.EnsureSuccessStatusCode();

        // User A should not see B's projects
        var respA = await httpA.GetAsync(new Uri("/api/v1/dashboard", UriKind.Relative));
        respA.StatusCode.Should().Be(HttpStatusCode.OK);
        var bodyA = JsonSerializer.Deserialize<JsonElement>(await respA.Content.ReadAsStringAsync(), Json);

        var projectsA = bodyA.GetProperty("activeProjects").EnumerateArray().ToList();
        projectsA.Should().NotContain(p =>
            p.GetProperty("name").GetString() == secretProjectName,
            "User A should not see User B's projects");
    }
}
