using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class ClientTimeSummaryEndpointTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public ClientTimeSummaryEndpointTests(TrackFlowApiFactory factory)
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

    private static async Task<string> CreateClientAsync(HttpClient http)
    {
        var resp = await http.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"SummaryClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = $"ts-{Guid.NewGuid():N}@test.invalid",
        });
        resp.EnsureSuccessStatusCode();
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    private static async Task<string> CreateProjectAsync(HttpClient http, string clientId, double hourlyRate = 120)
    {
        var resp = await http.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"SummaryProj-{Guid.NewGuid():N}",
            budget = new { type = "money", amount = 1000m },
            hourlyRate,
            startDate = Today(),
            deadline = InDays(30),
        });
        resp.EnsureSuccessStatusCode();
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("id").GetString()!;
    }

    private static async Task LogTimeEntry(HttpClient http, string projectId, int hours, bool billable)
    {
        var start = DateTimeOffset.UtcNow.Date;
        var startedAt = new DateTimeOffset(start.Year, start.Month, start.Day, 9, 0, 0, TimeSpan.Zero);
        var endedAt = startedAt.AddHours(hours);
        var resp = await http.PostAsJsonAsync("/api/v1/time-entries", new
        {
            startedAt,
            endedAt,
            description = "test",
            isBillable = billable,
            projectId = Guid.Parse(projectId),
        });
        resp.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task HappyPath_OneBillableHour_ReturnsSummaryWithCorrectTotals()
    {
        var http = await LoginAsync();
        var clientId = await CreateClientAsync(http);
        var projectId = await CreateProjectAsync(http, clientId, hourlyRate: 120);
        await LogTimeEntry(http, projectId, hours: 1, billable: true);

        var resp = await http.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/time-summary", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);

        body.GetProperty("totalHours").GetDouble().Should().BeApproximately(1.0, 0.001);
        body.GetProperty("billableHours").GetDouble().Should().BeApproximately(1.0, 0.001);
        body.GetProperty("nonBillableHours").GetDouble().Should().BeApproximately(0.0, 0.001);
        body.GetProperty("totalAmount").GetDouble().Should().BeApproximately(120.0, 0.001);

        var byProject = body.GetProperty("byProject").EnumerateArray().ToList();
        byProject.Should().ContainSingle();
        byProject[0].GetProperty("projectId").GetString().Should().Be(projectId);
        byProject[0].GetProperty("hours").GetDouble().Should().BeApproximately(1.0, 0.001);
        byProject[0].GetProperty("amount").GetDouble().Should().BeApproximately(120.0, 0.001);
    }

    [Fact]
    public async Task WhenClientDoesNotExist_Returns404()
    {
        var http = await LoginAsync();

        var resp = await http.GetAsync(
            new Uri($"/api/v1/clients/{Guid.NewGuid()}/time-summary", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task WhenClientBelongsToAnotherUser_Returns404()
    {
        var httpA = await LoginAsync();
        var httpB = await LoginAsync();

        var clientId = await CreateClientAsync(httpA);

        var resp = await httpB.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/time-summary", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task WithNoTimeEntries_ReturnsSummaryWithZeroTotals()
    {
        var http = await LoginAsync();
        var clientId = await CreateClientAsync(http);

        var resp = await http.GetAsync(
            new Uri($"/api/v1/clients/{clientId}/time-summary", UriKind.Relative));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        body.GetProperty("totalHours").GetDouble().Should().Be(0.0);
        body.GetProperty("totalAmount").GetDouble().Should().Be(0.0);
        body.GetProperty("byProject").GetArrayLength().Should().Be(0);
    }
}
