using System.ComponentModel;

namespace Rag.Core.Answering;

/// <summary>What the model returns, as JSON. It isn't an answer until it has been checked.</summary>
/// <remarks>The old edition has its own field, so code can check its values without having to understand sentences.</remarks>
public sealed record AnswerDraft(
    [property: Description("True only if the sources answer the question, or a part of it")] bool Answered,
    [property: Description("The answer with source numbers like [1], or an empty text")] string Answer,
    [property: Description("Empty, unless a NOTE asks for it: what the old edition says, with its source numbers")] string OldEdition = "");
