using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Models;
using Rag.Core.Prompts;
using Rag.Core.Search;

namespace Rag.Core.Routing;

/// <summary>Completes a follow-up question, finds other words for it, and chooses where to search. All in one model call.</summary>
/// <param name="hasDatabase">True if the customer database can be chosen too, by users who may see it.</param>
/// <param name="hasTools">True if the assistant can also use tools, for example for the weather.</param>
public sealed class QueryPlanner(IChatClient model, FolderRules rules, bool hasDatabase = false, bool hasTools = false)
{
    /// <summary>Long answers in the chat add little to a follow-up question.</summary>
    private const int MessageLength = 800;

    private readonly PromptTemplate _template = PromptTemplate.Load("plan");

    /// <summary>The sources that this user may search.</summary>
    public IReadOnlyList<DocumentSource> Allowed(UserAccess user, SearchRequest request) => SourceCatalog.For(user, request, rules, hasDatabase, hasTools);

    /// <summary>Never fails because of the model. Then the question is searched as it is, everywhere the user may look.</summary>
    /// <param name="history">The last messages before this question, oldest first.</param>
    public async Task<QueryPlan> PlanAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage> history, CancellationToken cancel = default)
    {
        var allowed = Allowed(user, request);
        var everything = QueryPlan.Everything(request.Question, allowed) with { IsComplete = history.Count == 0 };
        if (allowed.Count == 0)
            return everything;

        // A follow-up nearly always refers to the last question. Shown together, the model often picked an older one.
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = string.Join('\n', allowed.Select(Describe)),
            ["older"] = Join(history.SkipLast(2)),
            ["previous"] = Join(history.TakeLast(2)),
            ["question"] = request.Question,
        });
        try
        {
            var response = await model.GetResponseAsync<QueryPlanDraft>(prompt, JsonReply.Options, cancellationToken: cancel);
            return response.TryGetResult(out var draft) && draft is not null
                ? PlanValidator.Check(draft, request.Question, [.. history.Select(message => message.Text)], allowed, request.Product)
                : everything;
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            // If Azure can't be used at all, the search says so next, with a clear message.
            return everything;
        }
    }

    private static string Join(IEnumerable<ChatMessage> messages) =>
        string.Join('\n', messages.Select(Describe)) is { Length: > 0 } text ? text : "(none)";

    internal static string Describe(DocumentSource source) =>
        $"- {source.Name}: {source.Description}" + (source.Products.Count > 0 ? $" Products: {string.Join(", ", source.Products)}." : "");

    private static string Describe(ChatMessage message) =>
        $"{(message.Role == ChatRole.User ? "User" : message.Role == ChatRole.Assistant ? "Assistant" : "Earlier")}: {(message.Text.Length > MessageLength ? message.Text[..MessageLength] : message.Text).ReplaceLineEndings(" ")}";
}
