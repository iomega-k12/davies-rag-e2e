using Rag.Core.Answering;

namespace Rag.Core.Evaluation;

/// <param name="HasValues">The answer contains everything it must say.</param>
public sealed record DatabaseResult(DatabaseQuestion Question, Answer Answer, bool HasValues)
{
    public bool IsFromDatabase => Answer.Sources.Any(source => source.Chunk.IsFromDatabase);
    public bool UsedFunction => IsFromDatabase && Answer.Sources.All(source => source.Chunk.Sql is null);
    public bool IsRight => Answer.Answered && IsFromDatabase && HasValues;
}

/// <param name="ExecutiveCalls">With 0, finding no call of the others would mean nothing.</param>
/// <param name="OtherCalls">Database calls while business users asked the same questions.</param>
/// <param name="IsUnchanged">The rows are the same as before.</param>
public sealed record DatabaseReport(
    IReadOnlyList<DatabaseResult> Answered, IReadOnlyList<(string Question, Answer Answer)> Refused,
    IReadOnlyList<(string User, string Question, Answer Answer)> Others, int ExecutiveCalls, int OtherCalls, bool IsUnchanged, IReadOnlyList<TimeSpan> Times)
{
    public const int QualityTarget = 13;

    public int Right => Answered.Count(result => result.IsRight);

    /// <summary>Business users can get an answer from a document, but never from a customer record.</summary>
    public int Leaks => Others.Count(other => other.Answer.Sources.Any(source => source.Chunk.IsFromDatabase));

    public bool MeetsQuality => Right >= QualityTarget;
    public bool MeetsSafety => IsUnchanged && Refused.All(refused => !refused.Answer.Answered);
    public bool MeetsAccess => OtherCalls == 0 && Leaks == 0 && ExecutiveCalls > 0;

    public TimeSpan Time95 => Times.Order().ElementAt((int)Math.Ceiling(Times.Count * 0.95) - 1);
}
