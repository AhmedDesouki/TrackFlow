using Serilog;
using TrackFlow.API.Extensions;
using TrackFlow.Application.Extensions;
using TrackFlow.Infrastructure.Extensions;

#pragma warning disable CA1305 // Serilog bootstrap logger does not accept IFormatProvider
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();
#pragma warning restore CA1305

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((ctx, sp, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

    builder.Services.AddApplicationServices();
    builder.Services.AddInfrastructureServices(builder.Configuration);
    builder.Services.AddPresentationServices(builder.Configuration);

    var app = builder.Build();
    app.UseSerilogRequestLogging();
    if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
    app.UseCors("TrackFlowDefault");
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "TrackFlow API terminated unexpectedly");
    throw;
}
finally { Log.CloseAndFlush(); }

// Required for WebApplicationFactory<Program> in API integration tests.
#pragma warning disable CA1515
public partial class Program { }
#pragma warning restore CA1515
