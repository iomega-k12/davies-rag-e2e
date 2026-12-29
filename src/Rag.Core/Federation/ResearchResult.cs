using Rag.Core.Context;
using Rag.Core.Reranking;
using Rag.Core.Search;

namespace Rag.Core.Federation;

/// <summary>Everything that all rounds found, chosen and ordered for the prompt.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="Sources">Customer records, then company documents, then websites.</param>
public sealed record ResearchResult(string Question, IReadOnlyList<SearchResult> Sources)
{
    /// <summary>The order of the first round, to show what reranking changed.</summary>
    public IReadOnlyList<RankedChunk> Ranking { get; init; } = [];

    /// <summary>Sentences for the user about what couldn't be searched.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];

    public bool ChangeRefused { get; init; }

    /// <summary>True if customer records or websites were part of a plan. They change, so the answer isn't stored.</summary>
    public bool UsedLiveData { get; init; }

    public int Rounds { get; init; } = 1;
}
