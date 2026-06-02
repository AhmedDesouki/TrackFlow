using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class UserPreferencesEndpointTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public UserPreferencesEndpointTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(string? email = null)
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon, email);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static async Task<string> CreateClientAsync(HttpClient client, string name = "PrefClient")
    {
        var resp = await client.PostAsJsonAsync("/api/v1/clients", new
        {
            name,
            industry = "Tech",
            email = "c@c.example.com",
            avatarColor = "sky"
        });
        resp.EnsureSuccessStatusCode();
        var body = JsonSerializer.Deserialize<JsonElement>(
            await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Get_FirstTime_Returns200WithNullClientId()
    {
        var client = await LoginAsync();

        var response = await client.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("lastSelectedClientId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Put_ValidClientId_Returns200AndPersists()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client, $"PutClient-{Guid.NewGuid():N}");

        var putResp = await client.PutAsJsonAsync(
            "/api/v1/user/preferences",
            new { lastSelectedClientId = clientId });
        putResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var getResp = await client.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        var body = JsonSerializer.Deserialize<JsonElement>(
            await getResp.Content.ReadAsStringAsync(), Json);
        body.GetProperty("lastSelectedClientId").GetString().Should().Be(clientId);
    }

    [Fact]
    public async Task Put_NonExistentClientId_Returns404WithFieldError()
    {
        var client = await LoginAsync();
        var fakeId = Guid.NewGuid().ToString();

        var response = await client.PutAsJsonAsync(
            "/api/v1/user/preferences",
            new { lastSelectedClientId = fakeId });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("errors").GetProperty("lastSelectedClientId")
            .EnumerateArray().Should().ContainSingle(e => e.GetString() == "not found");
    }

    [Fact]
    public async Task Put_ExplicitNull_ClearsSelection()
    {
        var client = await LoginAsync();
        var clientId = await CreateClientAsync(client, $"ClearClient-{Guid.NewGuid():N}");

        await client.PutAsJsonAsync("/api/v1/user/preferences",
            new { lastSelectedClientId = clientId });

        var clearResp = await client.PutAsJsonAsync("/api/v1/user/preferences",
            new { lastSelectedClientId = (string?)null });
        clearResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var getResp = await client.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        var body = JsonSerializer.Deserialize<JsonElement>(
            await getResp.Content.ReadAsStringAsync(), Json);
        body.GetProperty("lastSelectedClientId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Get_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Put_CrossUserClientId_Returns404()
    {
        var clientA = await LoginAsync();
        var clientB = await LoginAsync();

        var clientId = await CreateClientAsync(clientA, $"CrossClient-{Guid.NewGuid():N}");

        var response = await clientB.PutAsJsonAsync(
            "/api/v1/user/preferences",
            new { lastSelectedClientId = clientId });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
