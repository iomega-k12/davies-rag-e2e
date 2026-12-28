namespace Rag.Core.Chunking;

/// <param name="Index">Position in the document, starting at 1.</param>
/// <param name="Page">The page where the chunk's text starts.</param>
/// <param name="Text">The headings followed by the text, so the chunk makes sense without the rest of the document.</param>
/// <param name="Strategy">How the chunk was made, such as "heading" or "table".</param>
public sealed record Chunk(int Index, int Page, string Section, string Text, string Strategy)
{
    /// <summary>The text that becomes the embedding. It is the same as <see cref="Text"/> unless the chunker sets it.</summary>
    public string EmbeddingText { get; init; } = Text;
}
