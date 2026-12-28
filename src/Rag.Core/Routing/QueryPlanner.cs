using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Models;
using Rag.Core.Prompts;
using Rag.Core.Search;

namespace Rag.Core.Routing;

/// <summary>Completes a follow-up question, finds other words for it, and chooses where to search. All in one model call.</summary>
public sealed class QueryPlanner(IChatClient model, FolderRules rules)
{
    /// <summary>Long answers in the chat add little to a follow-up question.</summary>
    private const int MessageLength = 800;

    private readonly PromptTemplate _template = PromptTemplate.Load("plan");

    /// <summary>Never fails because of the model. Then the question is searched as it is, everywhere the user may look.</summary>
    /// <param name="history">The last messages before this question, oldest first.</param>
    public async Task<QueryPlan> PlanAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage> history, CancellationToken cancel = default)
    {
        var allowed = SourceCatalog.For(user, request, rules);
        var everything = QueryPlan.Everything(request.Question, allowed);
        if (allowed.Count == 0)
            return everything;

        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = string.Join('\n', allowed.Select(Describe)),
            ["history"] = history.Count == 0 ? "(none)" : string.Join('\n', history.Select(Describe)),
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

    private static string Describe(DocumentSource source) =>
        $"- {source.Name}: {source.Description}" + (source.Products.Count > 0 ? $" Products: {string.Join(", ", source.Products)}." : "");

    private static string Describe(ChatMessage message) =>
        $"{(message.Role == ChatRole.User ? "User" : "Assistant")}: {(message.Text.Length > MessageLength ? message.Text[..MessageLength] : message.Text).ReplaceLineEndings(" ")}";
}
