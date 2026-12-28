namespace Rag.Core.Search;

public sealed record SearchResult(float Score, string Title, int Page, string Section, string Text);
