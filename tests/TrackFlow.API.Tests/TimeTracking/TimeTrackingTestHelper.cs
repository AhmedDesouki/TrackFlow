using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TrackFlow.API.Tests.TimeTracking;

internal static class TimeTrackingTestHelper
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static async Task<string> CreateAndLoginAsync(HttpClient client, string? email = null)
    {
        var uniqueEmail = email ?? $"user-{Guid.NewGuid():N}@test.invalid";
        var password = "Password1234!";

        var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = uniqueEmail,
            password,
            displayName = "Test User",
        });
        reg.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = uniqueEmail,
            password,
        });
        login.EnsureSuccessStatusCode();

        var body = JsonSerializer.Deserialize<JsonElement>(
            await login.Content.ReadAsStringAsync(), Json);
        return body.GetProperty("accessToken").GetString()!;
    }

    public static HttpClient AuthorizedClient(TrackFlowApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
