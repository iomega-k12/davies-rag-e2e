using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Reranking;

namespace Rag.Tests;

/// <summary>Uses the real model. It is in the repository and needs no service.</summary>
public sealed class RerankerTests : IDisposable
{
    private const string Question = "How many people live in Berlin?";
    private const string Right = "Berlin had a population of 3,520,031 registered inhabitants in an area of 891.82 square kilometers.";
    private const string Wrong = "Berlin is well known for its museums.";

    private readonly CrossEncoderReranker _reranker = new(RerankerModel.Load(ProjectPaths.Find().RerankerModel));

    /// <summary>The publisher gives 8.607 and -4.320 for the full model. This one is rounded to 8 bits.</summary>
    [Fact]
    public void Scores_are_close_to_those_of_the_original_model()
    {
        var scores = _reranker.Score(Question, [Right, Wrong], TestContext.Current.CancellationToken);

        Assert.InRange(scores[0], 8.1, 9.1);
        Assert.InRange(scores[1], -4.8, -3.8);
    }

    [Fact]
    public void The_right_text_comes_first_and_keeps_its_details()
    {
        var right = FakeDocumentSearch.Chunk(Right);
        var ranked = _reranker.Rerank(Question, [FakeDocumentSearch.Chunk(Wrong), right], TestContext.Current.CancellationToken);

        Assert.Equal(right with { Score = ranked[0].Score }, ranked[0]);
        Assert.True(ranked[0].Score > ranked[1].Score);
    }

    [Fact]
    public void The_end_of_a_long_text_is_read_too()
    {
        var filler = string.Concat(Enumerable.Repeat("The weather was mild and the streets were quiet. ", 120));
        var scores = _reranker.Score(Question, [filler, filler + Right], TestContext.Current.CancellationToken);

        Assert.True(scores[1] > scores[0] + 3);
    }

    [Fact]
    public void The_parts_of_a_long_text_overlap_and_miss_nothing()
    {
        int[] ids = [.. Enumerable.Range(0, 1000)];
        var parts = CrossEncoderReranker.Split(ids, 400).ToList();

        Assert.All(parts, part => Assert.InRange(part.Length, 1, 400));
        Assert.Equal(ids, parts.SelectMany(part => part).Distinct());
        Assert.Equal([64, 64], parts.Zip(parts.Skip(1), (a, b) => a.Intersect(b).Count()));
        Assert.Single(CrossEncoderReranker.Split([], 400));
    }

    [Fact]
    public void A_changed_or_missing_file_is_refused()
    {
        var file = Path.GetTempFileName();
        try
        {
            Assert.Contains("has changed", Assert.Throws<RagException>(() => RerankerModel.Check(file, "00")).Message);
        }
        finally
        {
            File.Delete(file);
        }
        Assert.Contains("is missing", Assert.Throws<RagException>(() => RerankerModel.Check(file, "00")).Message);
    }

    public void Dispose() => _reranker.Dispose();
}
