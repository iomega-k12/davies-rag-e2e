using Microsoft.Extensions.AI;
using Rag.Core.Models;
using Rag.Core.Prompts;

namespace Rag.Core.WebSearch;

/// <summary>Turns the question into a short query without private details.</summary>
public sealed class WebQueryWriter(IChatClient model)
{
    private readonly PromptTemplate _template = PromptTemplate.Load("web-query");

    /// <returns>Null if there is nothing left to search for. Also if the reply can't be read, because then nobody looked for names.</returns>
    public async Task<string?> WriteAsync(WebSearchRequest request, CancellationToken cancel = default)
    {
        var prompt = _template.Fill(new Dictionary<string, string> { ["question"] = request.Question });
        var response = await model.GetResponseAsync<WebQueryDraft>(prompt, JsonReply.Options, cancellationToken: cancel);
        return response.TryGetResult(out var draft) && draft is { Query: not null, PrivateDetails: not null }
            ? QueryCleaner.Clean(draft.Query, draft.PrivateDetails, request.ChatWords)
            : null;
    }
}
