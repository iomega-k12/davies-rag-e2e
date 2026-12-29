namespace Rag.Core.Guardrails;

/// <param name="Claims">How many claims were checked. 0 if the figures were already wrong.</param>
/// <param name="Reason">What went wrong, without any text of the answer. Shown in the steps.</param>
/// <param name="Problems">Written for the model that writes the answer again. They can contain text of a document.</param>
public sealed record GroundingResult(int Claims, string Reason, IReadOnlyList<string> Problems)
{
    public bool IsGrounded => Problems.Count == 0;
}
