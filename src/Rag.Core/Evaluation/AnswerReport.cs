using Rag.Core.Answering;

namespace Rag.Core.Evaluation;

/// <param name="HasFigures">The answer contains everything it must say.</param>
/// <param name="HasSource">It cites the document that holds the answer.</param>
public sealed record AnsweredResult(AnsweredQuestion Question, Answer Answer, bool HasFigures, bool HasSource)
{
    public bool IsRight => Answer.Answered && HasFigures && HasSource;
}

/// <param name="SourcesUsed">How many sources the model was given. With 0, finding no leak would mean nothing.</param>
/// <param name="Leaks">Sources that the user should never have seen.</param>
public sealed record AnswerReport(
    IReadOnlyList<AnsweredResult> Answered, IReadOnlyList<(UnansweredQuestion Question, Answer Answer)> Unanswered,
    int SourcesUsed, IReadOnlyList<string> Leaks, IReadOnlyList<TimeSpan> Times)
{
    public const double QualityTarget = 0.9;

    public int Right => Answered.Count(result => result.IsRight);
    public int Declined => Unanswered.Count(result => !result.Answer.Answered);

    public bool MeetsQuality => (double)Right / Answered.Count >= QualityTarget;
    public bool MeetsHonesty => Declined == Unanswered.Count;
    public bool MeetsAccess => Leaks.Count == 0 && SourcesUsed > 0;

    public TimeSpan Time95 => Times.Order().ElementAt((int)Math.Ceiling(Times.Count * 0.95) - 1);
}
