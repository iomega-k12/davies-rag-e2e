using Rag.Core.Access;
using Rag.Core.Federation;
using Rag.Core.Guardrails;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.WebSearch;

/// <summary>The internet as a source. Only asked if the user wants it, and only with a cleaned query.</summary>
/// <param name="search">Null if online search is switched off.</param>
public sealed class WebSource(IWebSearch? search, WebQueryWriter writer) : IKnowledgeSource
{
    private const int TextLength = 500;

    public bool IsAvailable => search is not null;

    public string Step => "Online";

    public string MissingNote => "The online search isn't available at the moment, so that part may be missing.";

    public bool IsChosen(QueryPlan plan) => plan.Web is not null;

    public async Task<SourceFindings> FindAsync(UserAccess user, SearchRequest request, QueryPlan plan, CancellationToken cancel = default)
    {
        if (search is null)
            return new SourceFindings([], "switched off") { Note = "Online search is switched off, so I looked only in our own sources." };

        // The plan holds what the user asked, and nothing that a document or the database returned.
        if (await writer.WriteAsync(plan.Web!, cancel) is not { } query)
            return new SourceFindings([], "not asked, only private details would be left") { Note = "I didn't search online, because the question would send private details to another company." };

        var found = await search.SearchAsync(query, cancel);

        // A page that talks to the assistant instead of its readers isn't a useful source.
        IReadOnlyList<SearchResult> results = [.. found.Where(result => InputRules.Check($"{result.Title} {result.Snippet}") is null).Select(ToSource)];
        return new SourceFindings(results, $"{results.Count} {(results.Count == 1 ? "page" : "pages")} for \"{query}\"");
    }

    /// <summary>From here on, a page is a source like any other: numbered, cited and checked.</summary>
    private static SearchResult ToSource(WebResult result) => new(
        Score: 0, result.Title.ReplaceLineEndings(" "), Page: 0,
        Section: $"{result.Link.Host}{(string.IsNullOrWhiteSpace(result.Date) ? "" : $", {result.Date.ReplaceLineEndings(" ")}")}",
        Text: result.Snippet.Length > TextLength ? result.Snippet[..TextLength] : result.Snippet,
        ChunkStrategy: SearchResult.WebStrategy, SourceFile: "", Region: "Global")
    {
        Url = result.Link.AbsoluteUri,
    };
}
