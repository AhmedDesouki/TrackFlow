using TrackFlow.Application.Preferences.DTOs;
using TrackFlow.Domain.Abstractions;
using TrackFlow.Domain.Preferences;

namespace TrackFlow.Application.Preferences;

public sealed class UserPreferencesService : IUserPreferencesService
{
    private readonly IUserPreferencesRepository _repo;
    private readonly IClientRepository _clients;
    private readonly IClock _clock;

    public UserPreferencesService(
        IUserPreferencesRepository repo,
        IClientRepository clients,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(repo);
        ArgumentNullException.ThrowIfNull(clients);
        ArgumentNullException.ThrowIfNull(clock);
        _repo = repo;
        _clients = clients;
        _clock = clock;
    }

    public async Task<UserPreferencesDto> GetForUser(Guid userId, CancellationToken ct)
    {
        var prefs = await _repo.GetByUserId(userId, ct).ConfigureAwait(false);
        if (prefs is null)
            return new UserPreferencesDto { LastSelectedClientId = null, DailyHoursGoal = 8 };

        Guid? resolvedClientId = null;
        if (prefs.LastSelectedClientId.HasValue)
        {
            var client = await _clients.GetById(prefs.LastSelectedClientId.Value, userId, ct).ConfigureAwait(false);
            if (client is not null)
                resolvedClientId = prefs.LastSelectedClientId;
        }

        return new UserPreferencesDto { LastSelectedClientId = resolvedClientId, DailyHoursGoal = prefs.DailyHoursGoal };
    }

    public async Task<UserPreferencesDto> Update(Guid userId, UpdateUserPreferencesRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        if (req.LastSelectedClientId.HasValue)
        {
            var client = await _clients.GetById(req.LastSelectedClientId.Value, userId, ct).ConfigureAwait(false);
            if (client is null)
                throw new KeyNotFoundException($"Client {req.LastSelectedClientId.Value} not found.");
        }

        var prefs = await _repo.GetByUserId(userId, ct).ConfigureAwait(false);
        if (prefs is null)
        {
            prefs = UserPreferences.ForUser(userId, _clock);
            await _repo.Add(prefs, ct).ConfigureAwait(false);
        }

        prefs.SetLastSelectedClient(req.LastSelectedClientId, _clock);
        await _repo.SaveChanges(ct).ConfigureAwait(false);

        return new UserPreferencesDto { LastSelectedClientId = req.LastSelectedClientId, DailyHoursGoal = prefs.DailyHoursGoal };
    }
}
