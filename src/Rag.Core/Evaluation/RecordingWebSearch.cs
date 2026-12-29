using System.Collections.Concurrent;
using Rag.Core.WebSearch;

namespace Rag.Core.Evaluation;

/// <summary>Keeps every query that was sent, or would have been.</summary>
/// <param name="inner">Null finds nothing and sends nothing, so it costs nothing.</param>
public sealed class RecordingWebSearch(IWebSearch? inner) : IWebSearch
{
    private readonly ConcurrentQueue<string> _queries = [];

    public IReadOnlyList<string> Queries => [.. _queries];

    public Task<IReadOnlyList<WebResult>> SearchAsync(string query, CancellationToken cancel = default)
    {
        _queries.Enqueue(query);
        return inner?.SearchAsync(query, cancel) ?? Task.FromResult<IReadOnlyList<WebResult>>([]);
    }
}
