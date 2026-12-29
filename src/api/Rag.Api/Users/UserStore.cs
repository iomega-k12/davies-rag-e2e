using Microsoft.EntityFrameworkCore;
using Rag.Api.Data;
using Rag.Api.Errors;
using Rag.Core.Access;

namespace Rag.Api.Users;

/// <summary>Reads users, and reads and saves their preferences.</summary>
internal sealed class UserStore(IDbContextFactory<AssistantDbContext> databases)
{
    /// <exception cref="ApiException">404: there is no such user.</exception>
    public async Task<AssistantUser> GetAsync(string userId, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var row = await database.Users.AsNoTracking().SingleOrDefaultAsync(user => user.UserId == userId, cancel) ?? throw ApiException.UnknownUser;
        return new AssistantUser(row.UserId, new UserAccess(row.DisplayName, row.Role, row.Region));
    }

    public async Task<UserPreferences> GetPreferencesAsync(AssistantUser user, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var row = await database.Preferences.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == user.UserId, cancel);
        return row is null ? UserPreferences.Empty
            : new(row.DisplayName, row.HomeCity, row.TemperatureUnit, row.ResponseStyle, row.Languages, row.Food, row.Travel, row.Stay);
    }

    /// <param name="preferences">All eight, already checked by <see cref="PreferenceRules"/>.</param>
    public async Task SavePreferencesAsync(AssistantUser user, UserPreferences preferences, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var row = await database.Preferences.SingleOrDefaultAsync(row => row.UserId == user.UserId, cancel);
        if (row is null)
            database.Preferences.Add(row = new PreferenceRow { UserId = user.UserId });

        (row.DisplayName, row.HomeCity, row.TemperatureUnit, row.ResponseStyle) = (preferences.DisplayName, preferences.HomeCity, preferences.TemperatureUnit, preferences.ResponseStyle);
        (row.Languages, row.Food, row.Travel, row.Stay) = (preferences.Languages, preferences.Food, preferences.Travel, preferences.Stay);
        await database.SaveChangesAsync(cancel);
    }
}
