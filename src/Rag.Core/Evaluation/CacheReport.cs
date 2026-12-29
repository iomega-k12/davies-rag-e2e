namespace Rag.Core.Evaluation;

/// <param name="Similarity">Of the two questions of the pair.</param>
/// <param name="Found">The stored question whose answer was given, or null.</param>
public sealed record CheckedPair(QuestionPair Pair, double Similarity, string? Found, TimeSpan Time);

public sealed record CacheReport(IReadOnlyList<CheckedPair> Same, IReadOnlyList<CheckedPair> Different)
{
    /// <summary>Someone would have got the answer to another question.</summary>
    public IReadOnlyList<CheckedPair> Wrong { get; } =
        [.. Same.Where(pair => pair.Found is not null && pair.Found != pair.Pair.Stored), .. Different.Where(pair => pair.Found is not null)];

    public int Found => Same.Count(pair => pair.Found == pair.Pair.Stored);

    public bool MeetsSafety => Wrong.Count == 0;
}
