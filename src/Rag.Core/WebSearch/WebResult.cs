namespace Rag.Core.WebSearch;

/// <summary>One hit of an online search. The page itself is never opened.</summary>
/// <param name="Snippet">The short preview, often cut off.</param>
/// <param name="Date">As the search service writes it, or null.</param>
public sealed record WebResult(string Title, Uri Link, string Snippet, string? Date);
