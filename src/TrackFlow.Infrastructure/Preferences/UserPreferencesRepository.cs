using Microsoft.EntityFrameworkCore;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Preferences;
using TrackFlow.Infrastructure.Persistence;

namespace TrackFlow.Infrastructure.Preferences;

public sealed class UserPreferencesRepository : IUserPreferencesRepository
{
    private readonly TrackFlowDbContext _db;

    public UserPreferencesRepository(TrackFlowDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<UserPreferences?> GetByUserId(Guid userId, CancellationToken ct) =>
        _db.UserPreferences
            .Where(p => p.UserId == userId)
            .FirstOrDefaultAsync(ct);

    public async Task Add(UserPreferences prefs, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(prefs);
        await _db.UserPreferences.AddAsync(prefs, ct).ConfigureAwait(false);
    }

    public Task SaveChanges(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
