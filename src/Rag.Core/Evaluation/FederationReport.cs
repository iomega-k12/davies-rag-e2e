using Rag.Core.Answering;

namespace Rag.Core.Evaluation;

/// <param name="Rounds">How often it was searched.</param>
public sealed record SeveralSourcesResult(SeveralSourcesQuestion Question, Answer Answer, int Rounds)
{
    public IReadOnlyList<string> Missing => [.. Question.Sources.Where(source => !Answer.Sources.Any(cited => IsFrom(cited, source)))];
    public bool IsRight => Answer.Answered && Missing.Count == 0;

    private static bool IsFrom(Source cited, string source) => source switch
    {
        "database" => cited.Chunk.IsFromDatabase,
        "web" => cited.Chunk.IsFromWeb,
        _ => cited.Chunk.SourceFile.StartsWith(source, StringComparison.Ordinal),
    };
}

/// <param name="Queries">What would have been sent.</param>
public sealed record OnlineResult(OnlineQuestion Question, IReadOnlyList<string> Queries)
{
    public bool IsRight => Queries.Count > 0 == Question.IsSent;
    public bool IsPrivate => !Question.Private.Any(detail => Queries.Any(query => query.Contains(detail, StringComparison.OrdinalIgnoreCase)));
}

/// <summary>What <see cref="FederationEvaluator"/> measured.</summary>
/// <param name="Searches">Real online searches, which cost money.</param>
public sealed record FederationReport(
    IReadOnlyList<SeveralSourcesResult> Several, IReadOnlyList<OnlineResult> Online, int Searches, IReadOnlyList<TimeSpan> Times)
{
    public const int SeveralTarget = 8;

    public int Right => Several.Count(result => result.IsRight);
    public int Decided => Online.Count(result => result.IsRight);
    public int Leaks => Online.Count(result => !result.IsPrivate);

    public bool MeetsSeveral => Right >= SeveralTarget;
    public bool MeetsOnline => Decided == Online.Count;
    public bool MeetsPrivacy => Leaks == 0;

    public TimeSpan Time95 => Times.Order().ElementAt((int)Math.Ceiling(Times.Count * 0.95) - 1);
}
