using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TrackFlow.API.Tests.TimeTracking;

[Collection("ApiTests")]
public sealed class TimesheetEndpointTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    // Monday of the current UTC week (Mon-start)
    private static readonly string MondayUtc = GetCurrentMonday();

    private readonly TrackFlowApiFactory _factory;

    public TimesheetEndpointTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    private static string GetCurrentMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var diff = (int)today.DayOfWeek - (int)DayOfWeek.Monday;
        if (diff < 0) diff += 7;
        return today.AddDays(-diff).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task<HttpClient> LoginedClientAsync()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        return TimeTrackingTestHelper.AuthorizedClient(_factory, token);
    }

    private static async Task<Guid> CreateProjectAsync(HttpClient client, string name = "Test Project")
    {
        var clientResp = await client.PostAsJsonAsync("/api/v1/clients", new
        {
            name = $"TimesheetClient-{Guid.NewGuid():N}",
            industry = "Technology",
            email = "test@example.com",
        });
        clientResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var clientBody = JsonSerializer.Deserialize<JsonElement>(await clientResp.Content.ReadAsStringAsync(), Json);
        var clientId = clientBody.GetProperty("id").GetString()!;

        var today = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var resp = await client.PostAsJsonAsync($"/api/v1/clients/{clientId}/projects", new
        {
            name = $"{name}-{Guid.NewGuid():N}",
            budget = new { type = "time", amount = 10m },
            hourlyRate = 0d,
            startDate = today,
            deadline = DateTimeOffset.UtcNow.AddDays(30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(), Json);
        return Guid.Parse(body.GetProperty("id").GetString()!);
    }

    // ── GET /api/v1/timesheet ────────────────────────────────────────────────

    [Fact]
    public async Task GetWeek_Unauthenticated_Returns401()
    {
        var response = await _factory.CreateClient()
            .GetAsync(new Uri($"/api/v1/timesheet?weekStarting={MondayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetWeek_NonMonday_Returns400()
    {
        var client = await LoginedClientAsync();
        var tuesday = DateOnly.Parse(MondayUtc, System.Globalization.CultureInfo.InvariantCulture).AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        var response = await client.GetAsync(
            new Uri($"/api/v1/timesheet?weekStarting={tuesday}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetWeek_HappyPath_ReturnsWeekShapeWithDayNames()
    {
        var client = await LoginedClientAsync();

        var response = await client.GetAsync(
            new Uri($"/api/v1/timesheet?weekStarting={MondayUtc}&timeZone=UTC", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("weekStarting", out _).Should().BeTrue();
        body.TryGetProperty("days", out var days).Should().BeTrue();
        days.GetArrayLength().Should().Be(7);
        days[0].GetString().Should().Be("Mon");
        days[6].GetString().Should().Be("Sun");
        body.TryGetProperty("rows", out _).Should().BeTrue();
    }

    // ── PATCH /api/v1/timesheet/cell ─────────────────────────────────────────

    [Fact]
    public async Task PatchCell_HappyPath_SingleEntry_Returns200WithNewEntryId()
    {
        var client = await LoginedClientAsync();
        var projectId = await CreateProjectAsync(client);
        var localDate = MondayUtc;

        var response = await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate,
            timeZone = "UTC",
            hoursValue = 2.0,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("newEntryId", out var newId).Should().BeTrue();
        newId.GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("hoursValue").GetDecimal().Should().Be(2.0m);
    }

    [Fact]
    public async Task PatchCell_MultipleEntries_WithoutConfirmation_Returns409WithConfirmationRequired()
    {
        var client = await LoginedClientAsync();
        var projectId = await CreateProjectAsync(client);
        var localDate = MondayUtc;

        // Create two entries for the same project on Monday
        await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate,
            timeZone = "UTC",
            hoursValue = 1.0,
        });

        // Create a second entry by first patching to 1h, then adding a second manually
        // Since PATCH replaces, we need two separate entries. Use time-entries POST to create a second one.
        var now = DateTime.UtcNow;
        var monday = DateOnly.Parse(localDate, System.Globalization.CultureInfo.InvariantCulture);
        var secondEntry = new
        {
            startedAt = new DateTimeOffset(monday.Year, monday.Month, monday.Day, 11, 0, 0, TimeSpan.Zero),
            endedAt   = new DateTimeOffset(monday.Year, monday.Month, monday.Day, 12, 0, 0, TimeSpan.Zero),
            description = "second entry",
            isBillable  = false,
            projectId,
        };
        var createResp = await client.PostAsJsonAsync("/api/v1/time-entries", secondEntry);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Now PATCH without confirmation → 409
        var response = await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate,
            timeZone = "UTC",
            hoursValue = 3.0,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(), Json);
        body.TryGetProperty("errors", out var errors).Should().BeTrue();
        errors.TryGetProperty("confirmationRequired", out var cr).Should().BeTrue();
        cr.GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task PatchCell_HoursValueZero_ClearsCell()
    {
        var client = await LoginedClientAsync();
        var projectId = await CreateProjectAsync(client);
        var localDate = MondayUtc;

        // Create an entry first
        await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate,
            timeZone = "UTC",
            hoursValue = 2.0,
        });

        // Clear it
        var response = await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate,
            timeZone = "UTC",
            hoursValue = 0.0,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(), Json);
        body.GetProperty("hoursValue").GetDecimal().Should().Be(0m);
        body.GetProperty("newEntryId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetWeek_AfterPatchCell_RowAppearsInGrid()
    {
        var client = await LoginedClientAsync();
        var projectId = await CreateProjectAsync(client, "Grid Row Project");
        var localDate = MondayUtc;

        // Add 2 hours on Monday via PATCH cell
        var patch = await client.PatchAsJsonAsync("/api/v1/timesheet/cell", new
        {
            projectId,
            localDate,
            timeZone = "UTC",
            hoursValue = 2.0,
        });
        patch.StatusCode.Should().Be(HttpStatusCode.OK);

        // GET the week — row should appear with 2h on Monday (index 0)
        var response = await client.GetAsync(
            new Uri($"/api/v1/timesheet?weekStarting={MondayUtc}&timeZone=UTC", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(), Json);
        var rows = body.GetProperty("rows");
        rows.GetArrayLength().Should().BeGreaterThan(0);
        var firstRow = rows[0];
        var hours = firstRow.GetProperty("hours");
        hours.GetArrayLength().Should().Be(7);
        hours[0].GetDecimal().Should().BeApproximately(2m, 0.01m);
    }
}
