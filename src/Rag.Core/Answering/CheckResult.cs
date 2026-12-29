namespace Rag.Core.Answering;

/// <summary>Either an answer that may be shown, or what is wrong with the draft.</summary>
/// <param name="Problem">Written for the model, which gets it with the second attempt. It can contain figures from a document.</param>
/// <param name="Reason">A few fixed words for the user and the log.</param>
public sealed record CheckResult(Answer? Answer, string? Problem, string? Reason)
{
    /// <summary>What the checks found, for the steps.</summary>
    public string? Detail { get; init; }

    public static CheckResult Accept(Answer answer) => new(answer, null, null);
    public static CheckResult Reject(string reason, string problem) => new(null, problem, reason);
}
