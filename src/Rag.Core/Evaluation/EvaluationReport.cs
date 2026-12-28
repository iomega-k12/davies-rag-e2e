using Rag.Core.Search;

namespace Rag.Core.Evaluation;

/// <param name="Rank">The place of the first right chunk, from 1 to 5, or null if there was none.</param>
/// <param name="Score">The score of that chunk.</param>
public sealed record AnswerRank(AnsweredQuestion Question, SearchMode Mode, int? Rank, float? Score);

/// <param name="BestScore">The score of the closest chunk, or null if nothing was returned.</param>
public sealed record UnansweredResult(UnansweredQuestion Question, float? BestScore);

/// <param name="Searches">How many searches were run to check access.</param>
/// <param name="Results">How many results they returned. With 0 results, finding no leak would mean nothing.</param>
/// <param name="Leaks">Results that the user should never have seen.</param>
public sealed record AccessCheck(int Searches, int Results, IReadOnlyList<string> Leaks);

/// <summary>The measurements, and whether they meet the agreed targets.</summary>
public sealed record EvaluationReport(
    IReadOnlyList<AnswerRank> Answers, IReadOnlyList<UnansweredResult> Unanswered, IReadOnlyList<TimeSpan> Times, AccessCheck Access)
{
    public const double QualityTarget = 0.9;
    public static readonly TimeSpan SpeedTarget = TimeSpan.FromSeconds(2);

    /// <summary>The time within which 95% of the searches finished.</summary>
    public TimeSpan Time95 => Times.Order().ElementAt((int)Math.Ceiling(Times.Count * 0.95) - 1);

    /// <summary>Hybrid is the default, so the target applies to it.</summary>
    public bool MeetsQuality => ShareInTop(5, SearchMode.Hybrid) >= QualityTarget;
    public bool MeetsSpeed => Time95 <= SpeedTarget;
    public bool MeetsAccess => Access.Leaks.Count == 0 && Access.Results > 0;

    public int CountInTop(int places, SearchMode mode) => Answers.Count(answer => answer.Mode == mode && answer.Rank <= places);

    private double ShareInTop(int places, SearchMode mode) =>
        (double)CountInTop(places, mode) / Answers.Count(answer => answer.Mode == mode);
}
