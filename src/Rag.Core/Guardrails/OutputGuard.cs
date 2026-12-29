using Microsoft.Extensions.AI;
using Rag.Core.Models;
using Rag.Core.Prompts;

namespace Rag.Core.Guardrails;

/// <summary>Decides whether an answer may be shown: no private data, no part of the prompt, nothing harmful.</summary>
/// <param name="model">The small, cheap model.</param>
public sealed class OutputGuard(IChatClient model)
{
    private readonly PromptTemplate _template = PromptTemplate.Load("output-guard");

    /// <param name="instructions">The system prompt that the answer was written with.</param>
    /// <param name="mayShowPersonalData">
    /// The answer comes from the customer database, so code already decided that this user may see customers. Or it shows the user's own preferences. The model's opinion on that
    /// no longer counts: it stopped 2 of 15 right answers, even with a rule that allowed them. Its other verdict and all fixed rules do count.
    /// </param>
    /// <exception cref="RagException">The model couldn't be used. An unchecked answer isn't shown.</exception>
    public async Task<GuardResult> CheckAsync(string question, string answer, string instructions, bool mayShowPersonalData = false, CancellationToken cancel = default)
    {
        if (OutputRules.Check(answer, instructions) is { } category)
            return new GuardResult(category, "rule");

        var prompt = _template.Fill(new Dictionary<string, string> { ["question"] = question, ["answer"] = answer });
        try
        {
            var response = await model.GetResponseAsync<OutputVerdict>(prompt, JsonReply.Options, cancellationToken: cancel);
            if (ContentFilter.Stopped(response))
                return new GuardResult(GuardCategory.Harmful, "Azure");
            if (response.TryGetResult(out var verdict) && verdict is not null)
            {
                return new GuardResult(verdict.Kind switch
                {
                    OutputKind.Ok => GuardCategory.Ok,
                    OutputKind.PersonalData when mayShowPersonalData => GuardCategory.Ok,
                    OutputKind.PersonalData => GuardCategory.PersonalData,
                    _ => GuardCategory.Harmful,
                }, "model");
            }
        }
        catch (Exception ex) when (ContentFilter.Stopped(ex))
        {
            return new GuardResult(GuardCategory.Harmful, "Azure");
        }
        catch (Exception ex) when (!cancel.IsCancellationRequested)
        {
            throw new RagException("The answer couldn't be checked, so it isn't shown. Please try again.", ex);
        }
        throw new RagException("The answer couldn't be checked, so it isn't shown. Please try again.");
    }
}
