using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.API.Tests;

public sealed class TrackFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string FallbackConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=TrackFlow_test;Trusted_Connection=True;MultipleActiveResultSets=true";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<TrackFlowDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            var testConnection = Environment.GetEnvironmentVariable("TRACKFLOW_TEST_CONNECTION")
                ?? FallbackConnection;

            services.AddDbContext<TrackFlowDbContext>(o => o.UseSqlServer(testConnection));
        });

        builder.UseSetting("Jwt:SigningKey", "test-signing-key-that-is-at-least-32-characters-long-for-test");
        builder.UseSetting("Jwt:Issuer", "test");
        builder.UseSetting("Jwt:Audience", "test");
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:5173");
        builder.UseSetting("ConnectionStrings:Default",
            Environment.GetEnvironmentVariable("TRACKFLOW_TEST_CONNECTION") ?? FallbackConnection);
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        await db.Database.MigrateAsync().ConfigureAwait(false);
    }

    public new async Task DisposeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackFlowDbContext>();
        await db.Database.EnsureDeletedAsync().ConfigureAwait(false);
        await base.DisposeAsync().ConfigureAwait(false);
    }
}
