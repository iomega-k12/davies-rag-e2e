using Rag.Core.Parsing;

namespace Rag.Core.Chunking;

/// <summary>Splits by number of words. For scanned pages, because OCR gives no font sizes or reliable headings.</summary>
/// <remarks>The overlap keeps a sentence that is cut at the end of one chunk complete in the next.</remarks>
public static class FixedSizeChunker
{
    public const string Strategy = "fixed";
    public const int WordsPerChunk = 250;
    public const int OverlapWords = 40;

    /// <param name="title">Starts every chunk, because there are no headings to say which document it comes from.</param>
    public static List<Chunk> Split(IEnumerable<OcrPage> pages, string title)
    {
        // Pages are joined first, so a sentence that continues on the next page stays together.
        var words = pages
            .SelectMany(page => page.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), (page, text) => (Text: text, page.Page))
            .ToList();
        var chunks = new List<Chunk>();

        for (var start = 0; start < words.Count; start += WordsPerChunk - OverlapWords)
        {
            var part = words.Skip(start).Take(WordsPerChunk).ToList();
            var page = part[0].Page;
            var body = string.Join(' ', part.Select(word => word.Text));
            chunks.Add(new Chunk(chunks.Count + 1, page, $"Scanned page {page}", $"{title}\n\n{body}", Strategy)
            {
                // Keyword search needs the title. In an embedding, the same words in every chunk would hide what each one is about.
                EmbeddingText = body,
            });
            if (start + WordsPerChunk >= words.Count)
                break;
        }
        return chunks;
    }
}
