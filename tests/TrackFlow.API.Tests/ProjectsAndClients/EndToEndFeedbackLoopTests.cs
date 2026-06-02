using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.API.Tests.TimeTracking;

namespace TrackFlow.API.Tests.ProjectsAndClients;

[Collection("ApiTests")]
public sealed class EndToEndFeedbackLoopTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public EndToEndFeedbackLoopTests(TrackFlowApiFactory factory)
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

    [Fact]
    public async Task LogOneHourBillable_ProjectAndTaskAndClientSummaryReflectCorrectTotals()
    {
        var client = await LoginAsync();

        // Seed: client
        var clientResp = await client.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"FeedbackClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "fb@test.invalid",
        });
        clientResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientBody = JsonSerializer.Deserialize<JsonElement>(await clientResp.Content.ReadAsStringAsync(), Json);
        var clientId = clientBody.GetProperty("id").GetString()!;

        // Seed: project — budget = money/1000, hourlyRate = 120
        var projectResp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"FeedbackProj-{Guid.NewGuid():N}",
            budget = new { type = "money", amount = 1000m },
            hourlyRate = 120d,
            startDate = Today(),
            deadline = InDays(30),
        });
        projectResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var projectBody = JsonSerializer.Deserialize<JsonElement>(await projectResp.Content.ReadAsStringAsync(), Json);
        var projectId = projectBody.GetProperty("id").GetString()!;

        // Seed: task
        var taskResp = await client.PostAsJsonAsync($"/api/v1/projects/{projectId}/tasks", new
        {
            name = $"FeedbackTask-{Guid.NewGuid():N}",
            type = "category",
            billable = true,
        });
        taskResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var taskBody = JsonSerializer.Deserialize<JsonElement>(await taskResp.Content.ReadAsStringAsync(), Json);
        var taskId = taskBody.GetProperty("id").GetString()!;

        // Post 1h billable time entry against the project + task
        var day = DateTimeOffset.UtcNow.Date;
        var startedAt = new DateTimeOffset(day.Year, day.Month, day.Day, 9, 0, 0, TimeSpan.Zero);
        var endedAt = startedAt.AddHours(1);

        var entryResp = await client.PostAsJsonAsync("/api/v1/time-entries", new
        {
            startedAt,
            endedAt,
            description = "billable work",
            isBillable = true,
            projectId = Guid.Parse(projectId),
            taskId = Guid.Parse(taskId),
        });
        entryResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Assert project totals
        var listResp = await client.GetAsync(new Uri($"/api/v1/clients/{clientId}/projects?showArchived=false", UriKind.Relative));
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var projects = JsonSerializer.Deserialize<JsonElement>(await listResp.Content.ReadAsStringAsync(), Json);
        var proj = projects.EnumerateArray().First(p => p.GetProperty("id").GetString() == projectId);

        proj.GetProperty("loggedHours").GetDouble().Should().BeApproximately(1.0, 0.001);
        proj.GetProperty("loggedAmount").GetDouble().Should().BeApproximately(120.0, 0.001);
        proj.GetProperty("billableHours").GetDouble().Should().BeApproximately(1.0, 0.001);
        proj.GetProperty("health").GetProperty("burnPercent").GetDouble().Should().BeApproximately(12.0, 0.001);

        var task = proj.GetProperty("tasks").EnumerateArray()
            .First(t => t.GetProperty("id").GetString() == taskId);
        task.GetProperty("loggedHours").GetDouble().Should().BeApproximately(1.0, 0.001);

        // Assert client time summary
        var summaryResp = await client.GetAsync(new Uri($"/api/v1/clients/{clientId}/time-summary", UriKind.Relative));
        summaryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var summary = JsonSerializer.Deserialize<JsonElement>(await summaryResp.Content.ReadAsStringAsync(), Json);
        summary.GetProperty("totalHours").GetDouble().Should().BeApproximately(1.0, 0.001);
        summary.GetProperty("billableHours").GetDouble().Should().BeApproximately(1.0, 0.001);

        var byProject = summary.GetProperty("byProject").EnumerateArray()
            .First(p => p.GetProperty("projectId").GetString() == projectId);
        byProject.GetProperty("hours").GetDouble().Should().BeApproximately(1.0, 0.001);
        byProject.GetProperty("amount").GetDouble().Should().BeApproximately(120.0, 0.001);
    }
}
