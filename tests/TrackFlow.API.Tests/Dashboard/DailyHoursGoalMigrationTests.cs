using System.Text.Json;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.API.Tests.TimeTracking;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.API.Tests.Dashboard;

[Collection("ApiTests")]
public sealed class DailyHoursGoalMigrationTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly TrackFlowApiFactory _factory;

    public DailyHoursGoalMigrationTests(TrackFlowApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task NewUserPreferencesRow_HasDefaultDailyHoursGoalOf8()
    {
        var anon = _factory.CreateClient();
        var token = await TimeTrackingTestHelper.CreateAndLoginAsync(anon);
        var http = TimeTrackingTestHelper.AuthorizedClient(_factory, token);

        var resp = await http.GetAsync(new Uri("/api/v1/user/preferences", UriKind.Relative));
        resp.EnsureSuccessStatusCode();

        var body = JsonSerializer.Deserialize<JsonElement>(
            await resp.Content.ReadAsStringAsync(), Json);

        body.GetProperty("dailyHoursGoal").GetInt32().Should().Be(8,
            "new UserPreferences rows must default to 8 hours/day");
    }

    [Fact]
    public async Task DailyHoursGoal_OutOfRange_ThrowsConstraintViolation()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();

        // Insert a valid preferences row first
        var userId = Guid.NewGuid();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO UserPreferences (Id, UserId, LastSelectedClientId, DailyHoursGoal, ColorIndex, CreatedAt, UpdatedAt, IsDeleted) " +
            "VALUES ({0}, {1}, NULL, 8, 0, GETUTCDATE(), GETUTCDATE(), 0)",
            Guid.NewGuid(), userId);

        // Attempting to set DailyHoursGoal = 25 should throw (CHECK constraint: 1–24)
        var act25 = async () => await db.Database.ExecuteSqlRawAsync(
            "UPDATE UserPreferences SET DailyHoursGoal = 25 WHERE UserId = {0}", userId);
        await act25.Should().ThrowAsync<SqlException>(
            "DailyHoursGoal = 25 violates the CHECK constraint (max 24)");

        // Attempting to set DailyHoursGoal = 0 should also throw
        var act0 = async () => await db.Database.ExecuteSqlRawAsync(
            "UPDATE UserPreferences SET DailyHoursGoal = 0 WHERE UserId = {0}", userId);
        await act0.Should().ThrowAsync<SqlException>(
            "DailyHoursGoal = 0 violates the CHECK constraint (min 1)");
    }
}
