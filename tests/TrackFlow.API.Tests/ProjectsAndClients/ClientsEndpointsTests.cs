using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class ClientsEndpointsTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public ClientsEndpointsTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(string? email = null)
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon, email);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static object ValidClientPayload(string name = "Acme Corp") => new
    {
        name,
        industry = "Technology",
        email = "contact@acme.example.com",
        avatarColor = "violet"
    };

    [Fact]
    public async Task Create_ValidPayload_Returns201WithLocationAndBody()
    {
        var client = await LoginAsync();

        var response = await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("id").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("name").GetString().Should().Be("Acme Corp");
        body.GetProperty("avatarColor").GetString().Should().Be("violet");
    }

    [Fact]
    public async Task Create_DuplicateName_CaseInsensitive_Returns409()
    {
        var client = await LoginAsync();

        await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("DupClient"));

        var response = await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("dupclient"));
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task List_SearchReturnsExpectedSubset()
    {
        var client = await LoginAsync();

        await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("SearchAcme1"));
        await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("SearchBeta2"));

        var response = await client.GetAsync(new Uri("/api/v1/clients?search=SearchAcme", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(
            await response.Content.ReadAsStringAsync(), Json);
        var array = body.EnumerateArray().ToList();
        array.Should().ContainSingle(e => e.GetProperty("name").GetString() == "SearchAcme1");
        array.Should().NotContain(e => e.GetProperty("name").GetString() == "SearchBeta2");
    }

    [Fact]
    public async Task GetById_OtherUsersClient_Returns404()
    {
        var clientA = await LoginAsync();
        var clientB = await LoginAsync();

        var createResp = await clientA.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("IsolatedClient"));
        var created = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json);
        var id = created.GetProperty("id").GetString()!;

        var response = await clientB.GetAsync(new Uri($"/api/v1/clients/{id}", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Patch_RenameToExistingName_Returns409()
    {
        var client = await LoginAsync();

        await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("OriginalName"));
        var createResp = await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload("OtherClient"));
        var created = JsonSerializer.Deserialize<JsonElement>(
            await createResp.Content.ReadAsStringAsync(), Json);
        var id = created.GetProperty("id").GetString()!;

        var response = await client.PatchAsJsonAsync(
            new Uri($"/api/v1/clients/{id}", UriKind.Relative),
            new { name = "OriginalName" });
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/clients", ValidClientPayload());
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
