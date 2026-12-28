namespace Rag.Core.Search;

public enum SearchMode
{
    /// <summary>By meaning, using embeddings.</summary>
    Semantic,

    /// <summary>By matching words, ranked with BM25.</summary>
    Keyword,

    /// <summary>Both, merged into one list.</summary>
    Hybrid,
}
