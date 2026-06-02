using System.Net;
using System.Text.Json;
using FluentAssertions;
using TrackFlow.Application.Health.Dtos;

namespace TrackFlow.API.Tests.Health;

[Collection("ApiTests")]
public sealed class HealthEndpointTests : IClassFixture<TrackFlowApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _client;

    public HealthEndpointTests(TrackFlowApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Get_Health_ReturnsHealthy_WhenDatabaseIsReachable()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/health", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var health = JsonSerializer.Deserialize<HealthResponse>(content, JsonOptions);

        health.Should().NotBeNull();
        health!.Status.Should().Be("healthy");
        health.Database.Connected.Should().BeTrue();
    }
}
