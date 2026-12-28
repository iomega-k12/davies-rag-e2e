using Rag.Core.Search;

namespace Rag.Core.Context;

/// <summary>Chooses the chunks for the prompt, best first, within a token limit.</summary>
/// <param name="compressor">Without one, whatever doesn't fit is left out.</param>
public sealed class ContextBuilder(ContextCompressor? compressor = null)
{
    /// <summary>About 10 chunks. More text costs more, and hides the important sentence.</summary>
    public const int TokenLimit = 3000;

    /// <summary>Kept free for shortened chunks, but only if some are needed.</summary>
    private const int ShortenedTokens = 1000;

    /// <summary>The old edition is a scan without headings. The reranker rates such text too low, so more than the best chunk is kept.</summary>
    private const int OldEditionChunks = 3;

    /// <summary>The reranker gives chunks that fit the question a score above 0. Usually these are 0 to 5.</summary>
    private const float Important = 0;

    /// <param name="candidates">Best first.</param>
    /// <param name="isRanked">False if the scores come from search. They don't say what is important.</param>
    public async Task<BuiltContext> BuildAsync(
        string question, IReadOnlyList<SearchResult> candidates, bool isRanked, CancellationToken cancel = default)
    {
        var chunks = BothEditionsFirst(WithoutDuplicates(candidates));
        var (whole, rest) = Fill(chunks, TokenLimit);
        if (whole.Count == 0)
            whole = [.. chunks.Take(1)];
        var important = isRanked ? rest.Where(chunk => chunk.Score > Important).ToList() : [];
        var before = Tokens([.. whole, .. important]);

        IReadOnlyList<SearchResult> shortened = [];
        if (important.Count > 0 && compressor is not null)
        {
            // The best chunks stay whole. The weaker ones share the room that is left.
            var (kept, others) = Fill(chunks, TokenLimit - ShortenedTokens);
            others = [.. others.Where(chunk => chunk.Score > Important)];
            shortened = await compressor.ShortenAsync(question, others, cancel);
            if (shortened.Count > 0)
            {
                whole = kept;
                shortened = Fill(shortened, TokenLimit - Tokens(kept)).Taken;
            }
        }
        return new BuiltContext(
            [.. whole, .. shortened], Tokens(whole) + Tokens(shortened), before, shortened.Count);
    }

    /// <summary>Takes whole chunks only: half a chunk could end before "except".</summary>
    private static (IReadOnlyList<SearchResult> Taken, IReadOnlyList<SearchResult> Left) Fill(IReadOnlyList<SearchResult> chunks, int limit)
    {
        List<SearchResult> taken = [], left = [];
        var used = 0;
        foreach (var chunk in chunks)
        {
            var size = TokenCounter.Count(chunk.Text);
            var fits = used + size <= limit;
            (fits ? taken : left).Add(chunk);
            used += fits ? size : 0;
        }
        return (taken, left);
    }

    /// <summary>A chunk whose text is completely inside another one adds nothing.</summary>
    private static IReadOnlyList<SearchResult> WithoutDuplicates(IReadOnlyList<SearchResult> chunks)
    {
        var texts = chunks.Select(chunk => string.Join(' ', chunk.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).ToList();
        return [.. chunks.Where((chunk, i) => !chunks.Where((other, j) =>
            j != i && other.SourceFile == chunk.SourceFile && texts[j].Contains(texts[i])
            // Of two equal texts, the first one stays.
            && (texts[j].Length > texts[i].Length || j < i)).Any())];
    }

    /// <summary>
    /// Customers can have the current or the old edition of a policy, and the answer covers both.
    /// So the best chunks of both come first, if the best chunk of all is from such a policy.
    /// </summary>
    private static IReadOnlyList<SearchResult> BothEditionsFirst(IReadOnlyList<SearchResult> chunks)
    {
        if (chunks.Count == 0)
            return chunks;

        static (string, string) Policy(SearchResult chunk) => (PolicyTitle.Parse(chunk.Title).Policy, chunk.Region);
        var first = chunks.Where(chunk => Policy(chunk) == Policy(chunks[0]))
            .GroupBy(chunk => chunk.Title)
            .SelectMany(edition => edition.Take(PolicyTitle.Parse(edition.Key).Year is null ? 1 : OldEditionChunks)).ToList();
        return [.. first, .. chunks.Except(first)];
    }

    private static int Tokens(IEnumerable<SearchResult> chunks) => chunks.Sum(chunk => TokenCounter.Count(chunk.Text));
}
