namespace Rag.Core.Search;

/// <param name="SourceFile">For example "us-policies/us-home.pdf".</param>
/// <param name="Region">US, EU or Global. The titles don't always show it.</param>
/// <param name="ChunkStrategy">How the chunk was made. The rows of a "table" chunk are on separate lines.</param>
public sealed record SearchResult(float Score, string Title, int Page, string Section, string Text, string ChunkStrategy, string SourceFile, string Region);
