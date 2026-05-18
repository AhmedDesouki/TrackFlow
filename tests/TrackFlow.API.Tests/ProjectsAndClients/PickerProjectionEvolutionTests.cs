using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

/// <summary>
/// Verifies the evolution of GET /api/v1/projects (picker projection) in Spec 004:
/// - client name is populated on each option
/// - inactive projects excluded by default, included with ?includeInactive=true
/// </summary>
[Collection("ApiTests")]
public sealed class PickerProjectionEvolutionTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly TrackFlowApiFactory _factory;

    public PickerProjectionEvolutionTests(TrackFlowApiFactory factory)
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

    private static async Task<(string clientId, string activeId, string archivedId)> SeedAsync(HttpClient client)
    {
        var clientResp = await client.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"PickerClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "picker@test.invalid",
        });
        clientResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientBody = JsonSerializer.Deserialize<JsonElement>(
            await clientResp.Content.ReadAsStringAsync(), Json);
        var clientId = clientBody.GetProperty("id").GetString()!;

        async Task<string> CreateProject(string? status)
        {
            var body = new Dictionary<string, object>
            {
                ["name"]       = $"Proj-{Guid.NewGuid():N}",
                ["budget"]     = new { type = "time", amount = 8m },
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

        var activeId   = await CreateProject(null);
        var archivedId = await CreateProject("archived");
        return (clientId, activeId, archivedId);
    }

    [Fact]
    public async Task GetProjects_Default_ExcludesArchivedAndPopulatesClientName()
    {
        var client = await LoginAsync();
        var (_, activeId, archivedId) = await SeedAsync(client);

        var resp = await client.GetAsync(new Uri("/api/v1/projects", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        var items = body.EnumerateArray().ToList();

        var ids = items.Select(p => p.GetProperty("id").GetString()).ToList();
        ids.Should().Contain(activeId);
        ids.Should().NotContain(archivedId);

        // client name populated (not null/empty)
        var activeItem = items.First(p => p.GetProperty("id").GetString() == activeId);
        activeItem.GetProperty("client").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetProjects_IncludeInactiveTrue_ReturnsBothActiveAndArchivedProjects()
    {
        var client = await LoginAsync();
        var (_, activeId, archivedId) = await SeedAsync(client);

        var resp = await client.GetAsync(
            new Uri("/api/v1/projects?includeInactive=true", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        var ids = body.EnumerateArray()
            .Select(p => p.GetProperty("id").GetString())
            .ToList();

        ids.Should().Contain(activeId);
        ids.Should().Contain(archivedId);
    }
}
