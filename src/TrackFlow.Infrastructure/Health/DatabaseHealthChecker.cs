using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TrackFlow.Application.Health.Services;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Health;

public sealed class DatabaseHealthChecker : IDatabaseHealthChecker
{
    private readonly TrackFlowDbContext _dbContext;

    public DatabaseHealthChecker(TrackFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(bool Connected, int LatencyMs)> CheckAsync(CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var connected = await _dbContext.Database.CanConnectAsync(ct).ConfigureAwait(false);
            stopwatch.Stop();
            return (connected, (int)stopwatch.ElapsedMilliseconds);
        }
        catch (SqlException)
        {
            stopwatch.Stop();
            return (false, (int)stopwatch.ElapsedMilliseconds);
        }
        catch (DbUpdateException)
        {
            stopwatch.Stop();
            return (false, (int)stopwatch.ElapsedMilliseconds);
        }
    }
}
