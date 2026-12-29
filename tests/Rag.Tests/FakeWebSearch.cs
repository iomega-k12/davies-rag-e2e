using Rag.Core;
using Rag.Core.WebSearch;

namespace Rag.Tests;

/// <summary>Stands in for Serper, and keeps every query that would have left the company.</summary>
internal sealed class FakeWebSearch(params WebResult[] results) : IWebSearch
{
    public List<string> Queries { get; } = [];

    public bool IsDown { get; init; }

    public static WebResult Page(string snippet = "People can ask to delete their data.") =>
        new("Article 17", new Uri("https://law.example/art-17"), snippet, "2 May 2026");

    public Task<IReadOnlyList<WebResult>> SearchAsync(string query, CancellationToken cancel = default)
    {
        Queries.Add(query);
        return IsDown ? Task.FromException<IReadOnlyList<WebResult>>(new RagException("down")) : Task.FromResult<IReadOnlyList<WebResult>>(results);
    }
}
