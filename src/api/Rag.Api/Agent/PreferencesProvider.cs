using Microsoft.Agents.AI;
using Rag.Api.Users;

namespace Rag.Api.Agent;

/// <summary>Tells the agent which city the user means by "here". Only used together with the tools.</summary>
/// <remarks>Only checked values are instructions. Free text, such as the food preference, is read with a tool.</remarks>
internal sealed class PreferencesProvider(UserPreferences preferences) : AIContextProvider
{
    protected override ValueTask<AIContext> ProvideAIContextAsync(InvokingContext context, CancellationToken cancellationToken = default) => new(new AIContext
    {
        Instructions = preferences.HomeCity is { } city
            ? $"The user's home city is {city}. Use it for the weather or the time if the user names no city."
            : "The user has no home city yet. If the user asks for the weather or the time without a city, use the tool with an empty city.",
    });
}
