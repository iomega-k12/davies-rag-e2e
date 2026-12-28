using Microsoft.Extensions.AI;

namespace Rag.Core.Answering;

/// <summary>Everything the model needs to write the answer, or a finished reply if it isn't needed at all.</summary>
/// <param name="Finished">Set if the question is already settled, for example because nothing was found.</param>
public sealed record PreparedAnswer(IReadOnlyList<Source> Sources, IReadOnlyList<ChatMessage> Prompt, Answer? Finished = null)
{
    /// <summary>Set if the sources hold two editions of a policy and the question names neither.</summary>
    internal PolicyEditions? Editions { get; init; }
}
