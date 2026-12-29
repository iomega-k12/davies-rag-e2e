using Microsoft.AspNetCore.Http.HttpResults;
using Rag.Api.Users;

namespace Rag.Api.Endpoints;

internal static class PreferenceEndpoints
{
    public static void MapPreferences(this IEndpointRouteBuilder api)
    {
        api.MapGet("/users/{userId}/preferences", async (string userId, UserStore users, CancellationToken cancel) =>
            TypedResults.Ok(await users.GetPreferencesAsync(await users.GetAsync(userId, cancel), cancel)))
            .WithTags("Users").WithSummary("Read all eight preferences")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPut("/users/{userId}/preferences", async Task<Results<Ok<UserPreferences>, ValidationProblem>> (
            string userId, UserPreferences wanted, UserStore users, CancellationToken cancel) =>
        {
            var user = await users.GetAsync(userId, cancel);
            var preferences = PreferenceRules.Check(wanted, out var problems);
            if (problems.Count > 0)
                return TypedResults.ValidationProblem(problems, title: "Some preferences can't be saved.");

            await users.SavePreferencesAsync(user, preferences, cancel);
            return TypedResults.Ok(preferences);
        })
        .WithTags("Users").WithSummary("Save all eight preferences")
        .WithDescription("Replaces all of them. A missing field or null clears that one.")
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
