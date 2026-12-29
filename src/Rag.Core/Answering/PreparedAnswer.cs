using Microsoft.Extensions.AI;
using Rag.Core.Caching;
using Rag.Core.Reranking;

namespace Rag.Core.Answering;

/// <summary>Everything the model needs to write the answer, or a finished reply if it isn't needed at all.</summary>
/// <param name="Finished">Set if the question is already settled, for example because nothing was found.</param>
public sealed record PreparedAnswer(IReadOnlyList<Source> Sources, IReadOnlyList<ChatMessage> Prompt, Answer? Finished = null)
{
    /// <summary>The question as it was understood, complete without the chat.</summary>
    public string Question { get; init; } = "";

    /// <summary>All candidates in their new order, to show what reranking changed. Empty without it.</summary>
    public IReadOnlyList<RankedChunk> Ranking { get; init; } = [];

    /// <summary>How often it was searched.</summary>
    public int Rounds { get; init; } = 1;

    /// <summary>True if the writer may use its tools for this question, for example to look up the weather.</summary>
    public bool UsesTools { get; init; }

    /// <summary>The reply if the sources hold no answer.</summary>
    internal Answer Declined { get; init; } = Answer.Declined;

    /// <summary>Sentences about what couldn't be searched, for the end of the answer.</summary>
    internal IReadOnlyList<string> Notes { get; init; } = [];

    /// <summary>Where to store the answer once it passed all checks. Null if it isn't stored.</summary>
    internal CacheSlot? CacheSlot { get; init; }

    /// <summary>Set if the sources hold two editions of a policy and the question names neither.</summary>
    internal PolicyEditions? Editions { get; init; }
}
