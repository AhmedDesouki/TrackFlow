using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.API.Tests.TimeTracking;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.API.Tests.ProjectsAndClients;

/// <summary>
/// R-011: Soft-deleted clients are invisible to all read paths and their
/// LastSelectedClientId preference resolves to null.
/// </summary>
[Collection("ApiTests")]
public sealed class SoftDeleteCascadeTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public SoftDeleteCascadeTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static string Today() =>
        DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string InDays(int days) =>
        DateTimeOffset.UtcNow.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task SoftDeleteClientAsync(string clientId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        var client = await db.Clients.FindAsync(Guid.Parse(clientId));
        client.Should().NotBeNull();
        client!.SoftDelete(clock);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task SoftDeleteClient_IsAbsentFromList()
    {
        var http = await LoginAsync();

        var createResp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SoftDel-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"sd-{Guid.NewGuid():N}@test.invalid",
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientId = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        await SoftDeleteClientAsync(clientId);

        var listResp = await http.GetAsync(new Uri("/api/v1/clients", UriKind.Relative));
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = JsonSerializer.Deserialize<JsonElement>(await listResp.Content.ReadAsStringAsync(), Json);
        var ids = list.EnumerateArray().Select(c => c.GetProperty("id").GetString()).ToList();
        ids.Should().NotContain(clientId);
    }

    [Fact]
    public async Task SoftDeleteClient_GetById_Returns404()
    {
        var http = await LoginAsync();

        var createResp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SoftDel-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"sd-{Guid.NewGuid():N}@test.invalid",
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientId = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        await SoftDeleteClientAsync(clientId);

        var getResp = await http.GetAsync(new Uri($"/api/v1/clients/{clientId}", UriKind.Relative));
        getResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SoftDeleteClient_LastSelectedClientIdResolvesToNull()
    {
        var http = await LoginAsync();

        // Create client and set it as lastSelectedClientId
        var createResp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SoftDel-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"sd-{Guid.NewGuid():N}@test.invalid",
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientId = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        var putResp = await http.PutAsJsonAsync("/api/v1/user/preferences", new
        {
            lastSelectedClientId = Guid.Parse(clientId),
        });
        putResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Confirm it's set
        var prefsBeforeResp = await http.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        var prefsBefore = JsonSerializer.Deserialize<JsonElement>(
            await prefsBeforeResp.Content.ReadAsStringAsync(), Json);
        prefsBefore.GetProperty("lastSelectedClientId").GetString().Should().Be(clientId);

        // Soft-delete the client
        await SoftDeleteClientAsync(clientId);

        // Preferences endpoint must now resolve the deleted client to null
        var prefsAfterResp = await http.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        prefsAfterResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var prefsAfter = JsonSerializer.Deserialize<JsonElement>(
            await prefsAfterResp.Content.ReadAsStringAsync(), Json);
        prefsAfter.GetProperty("lastSelectedClientId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task SoftDeleteClient_ProjectsAbsentFromClientProjectsList()
    {
        var http = await LoginAsync();

        var createResp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SoftDel-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"sd-{Guid.NewGuid():N}@test.invalid",
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientId = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        // Create a project under this client
        await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"Proj-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = Today(),
            deadline = InDays(30),
        });

        await SoftDeleteClientAsync(clientId);

        // The client project list endpoint should return 404 (client not found)
        var projResp = await http.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/projects", UriKind.Relative));
        projResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SoftDeleteClient_PickerProjectionExcludesItsProjects()
    {
        var http = await LoginAsync();

        var createResp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SoftDel-{Guid.NewGuid():N}",
            industry = "Tech",
            email = $"sd-{Guid.NewGuid():N}@test.invalid",
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientId = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        var projResp = await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"PickerProj-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = Today(),
            deadline = InDays(30),
        });
        var projectId = JsonSerializer.Deserialize<JsonElement>(
            await projResp.Content.ReadAsStringAsync(), Json)
            .GetProperty("id").GetString()!;

        // Soft-delete the client
        await SoftDeleteClientAsync(clientId);

        // Spec 002 picker must not include the deleted client's project
        var pickerResp = await http.GetAsync(new Uri("/api/v1/projects", UriKind.Relative));
        pickerResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var picker = JsonSerializer.Deserialize<JsonElement>(
            await pickerResp.Content.ReadAsStringAsync(), Json);
        var pickerIds = picker.EnumerateArray().Select(p => p.GetProperty("id").GetString()).ToList();
        pickerIds.Should().NotContain(projectId);
    }
}
