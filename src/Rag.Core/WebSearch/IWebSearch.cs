namespace Rag.Core.WebSearch;

/// <summary>Searches the internet. Tests replace it with a fake, so they never go online.</summary>
public interface IWebSearch
{
    /// <param name="query">Goes to an outside company, so <see cref="QueryCleaner"/> must have cleaned it.</param>
    /// <exception cref="RagException">The search service can't be used.</exception>
    Task<IReadOnlyList<WebResult>> SearchAsync(string query, CancellationToken cancel = default);
}
