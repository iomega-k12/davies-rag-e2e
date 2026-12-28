namespace Rag.Core.Evaluation;

/// <param name="Before">Position of the right chunk after search, or null if it wasn't among the candidates.</param>
/// <param name="After">Its position after reranking.</param>
/// <param name="IsInContext">True if the text that goes into the prompt still holds the answer.</param>
public sealed record RankedQuestion(string Question, int? Before, int? After, bool IsInContext, int Tokens, int Shortened, TimeSpan RerankTime);

/// <summary>What <see cref="RankingEvaluator"/> measured.</summary>
public sealed record RankingReport(IReadOnlyList<RankedQuestion> Questions)
{
    public const int QualityTarget = 29;
    public static readonly TimeSpan SpeedTarget = TimeSpan.FromSeconds(1);

    public int CountBefore(int top) => Questions.Count(question => question.Before <= top);
    public int CountAfter(int top) => Questions.Count(question => question.After <= top);

    public bool MeetsQuality => CountAfter(5) >= QualityTarget;
    public bool MeetsSpeed => Time95 <= SpeedTarget;

    public TimeSpan Time95 => Questions.Select(question => question.RerankTime).Order().ElementAt((int)Math.Ceiling(Questions.Count * 0.95) - 1);
}
