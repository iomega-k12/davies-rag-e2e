using Microsoft.Extensions.AI;
using Rag.Core.Models;
using Rag.Core.Prompts;

namespace Rag.Core.StructuredData;

/// <summary>Lets the model choose a function, or write SQL if none fits. All in one call, and nothing runs here.</summary>
public sealed class DatabaseRequestWriter(IChatClient model)
{
    private readonly PromptTemplate _template = PromptTemplate.Load("database");

    /// <param name="first">The first try and what was wrong with it, or null.</param>
    /// <returns>Null if the reply can't be read.</returns>
    public async Task<DatabaseRequest?> WriteAsync(string question, (DatabaseRequest Request, string Problem)? first, CancellationToken cancel = default)
    {
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["question"] = question,
            ["first"] = first is { } earlier
                ? $"\nYOUR FIRST TRY\n\n{earlier.Request.Action} {earlier.Request.Value} {earlier.Request.Sql}\nProblem: {earlier.Problem}"
                : "",
        });
        var response = await model.GetResponseAsync<DatabaseRequest>(prompt, JsonReply.Options, cancellationToken: cancel);
        return response.TryGetResult(out var request) && request is { Value: not null, Sql: not null }
            ? request with { Value = request.Value.Trim(), Sql = request.Sql.Trim() }
            : null;
    }
}
