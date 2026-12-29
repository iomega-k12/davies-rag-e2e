using Microsoft.Extensions.AI;

namespace Rag.Core.Answering;

/// <summary>Writes a draft from the prepared sources. The command line calls the model directly, and the API uses an agent.</summary>
public interface IAnswerWriter
{
    /// <param name="corrections">Empty for the first draft. Then the rejected draft, and what is wrong with it.</param>
    Task<WrittenDraft> WriteAsync(PreparedAnswer prepared, IReadOnlyList<ChatMessage> corrections, CancellationToken cancel = default);
}
