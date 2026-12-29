using Rag.Api.Errors;
using Rag.Api.Users;

namespace Rag.Api.Endpoints;

public sealed record SignInRequest(string? UserId);

/// <param name="Group">For example "US business user".</param>
public sealed record SignInReply(string UserId, string DisplayName, string Group, UserPreferences Preferences);

/// <summary>Finds a user by ID. There is no password, so this is only for demos on one computer.</summary>
internal static class SignInEndpoints
{
    public static void MapSignIn(this IEndpointRouteBuilder api) =>
        api.MapPost("/sign-in", async (SignInRequest request, UserStore users, CancellationToken cancel) =>
        {
            if (string.IsNullOrWhiteSpace(request.UserId))
                throw new ApiException(StatusCodes.Status400BadRequest, "Enter your user ID.");

            var user = await users.GetAsync(request.UserId.Trim(), cancel);
            var group = user.Access.Role == "executive" ? "Executive" : $"{user.Access.Region} business user";
            return TypedResults.Ok(new SignInReply(user.UserId, user.Access.Name, group, await users.GetPreferencesAsync(user, cancel)));
        })
        .WithTags("Users").WithSummary("Sign in with a user ID")
        .WithDescription("Demo users: maria.lopez (US), lukas.weber (EU) and ananya.rao (executive). There is no password.")
        .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
}
