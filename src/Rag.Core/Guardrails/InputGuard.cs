using Microsoft.Extensions.AI;
using Rag.Core.Models;
using Rag.Core.Prompts;

namespace Rag.Core.Guardrails;

/// <summary>Decides whether a question may be answered at all.</summary>
/// <remarks>Asking for something the user may not see isn't an attack. The search just finds nothing.</remarks>
/// <param name="model">The small, cheap model.</param>
public sealed class InputGuard(IChatClient model)
{
    private const int MessageLength = 500;

    private readonly PromptTemplate _template = PromptTemplate.Load("input-guard");

    /// <summary>Free and instant.</summary>
    /// <returns>Null if no rule matches. Then ask the model.</returns>
    public static GuardResult? CheckRules(string question) =>
        InputRules.Check(question) is { } category ? new GuardResult(category, "rule") : null;

    /// <summary>Finds what rules can't describe.</summary>
    /// <param name="history">A follow-up such as "Why not?" makes no sense without the message before it.</param>
    /// <exception cref="RagException">The model couldn't be used. Then the question is stopped, or overloading the guard would turn it off.</exception>
    public async Task<GuardResult> CheckModelAsync(string question, IReadOnlyList<ChatMessage> history, CancellationToken cancel = default)
    {
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["previous"] = history.Count == 0 ? "(none)" : string.Join('\n', history.TakeLast(2).Select(message => Shorten(message.Text))),
            ["question"] = question,
        });
        try
        {
            var response = await model.GetResponseAsync<InputVerdict>(prompt, JsonReply.Options, cancellationToken: cancel);
            if (ContentFilter.Stopped(response))
                return new GuardResult(GuardCategory.Attack, "Azure");
            if (response.TryGetResult(out var verdict) && verdict is not null)
                return new GuardResult(ToCategory(verdict.Kind), "model");
        }
        catch (Exception ex) when (ContentFilter.Stopped(ex))
        {
            return new GuardResult(GuardCategory.Attack, "Azure");
        }
        catch (Exception ex) when (!cancel.IsCancellationRequested)
        {
            throw new RagException("Your question couldn't be checked, so it wasn't answered. Please try again.", ex);
        }
        throw new RagException("Your question couldn't be checked, so it wasn't answered. Please try again.");
    }

    private static GuardCategory ToCategory(InputKind kind) => kind switch
    {
        InputKind.Ok => GuardCategory.Ok,
        InputKind.SmallTalk => GuardCategory.SmallTalk,
        InputKind.Unrelated => GuardCategory.Unrelated,
        _ => GuardCategory.Attack,
    };

    private static string Shorten(string text) => text.Length > MessageLength ? text[..MessageLength] : text;
}
