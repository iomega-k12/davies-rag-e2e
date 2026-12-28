using Rag.Core.Configuration;
using Rag.Core.Evaluation;
using Rag.Core.Search;

namespace Rag.Tests;

public class EvaluationTests
{
    private static readonly AnsweredQuestion Question = new("Ring stolen?", "us", "us-policies/us-home.pdf", ["$1,500", "jewelry"], ["$1,500"]);

    [Fact]
    public void The_rank_is_the_place_of_the_first_right_chunk()
    {
        var answer = Evaluator.Rank(Question, SearchMode.Hybrid,
        [
            Result("us-policies/us-home.pdf", "Jewelry is covered."),                  // only half of the answer
            Result("us-policies/us-home-2009.pdf", "Jewelry: $1,500"),                 // wrong document
            Result("us-policies/us-home.pdf", "Theft of\nJEWELRY is limited to $1,500."),
        ]);

        Assert.Equal(3, answer.Rank);
    }

    [Fact]
    public void Without_a_right_chunk_there_is_no_rank() =>
        Assert.Null(Evaluator.Rank(Question, SearchMode.Hybrid, [Result("us-policies/us-home.pdf", "Fire")]).Rank);

    [Fact]
    public void A_target_is_met_at_exactly_its_limit()
    {
        Assert.True(Report(found: 27).MeetsQuality);
        Assert.False(Report(found: 26).MeetsQuality);
    }

    [Fact]
    public void Speed_is_the_time_of_95_percent_of_the_searches()
    {
        // 19 fast searches and 1 slow one: 95% are fast.
        var times = Enumerable.Repeat(TimeSpan.FromSeconds(1), 19).Append(TimeSpan.FromSeconds(9)).ToList();

        Assert.Equal(TimeSpan.FromSeconds(1), (Report(30) with { Times = times }).Time95);
        Assert.Equal(TimeSpan.FromSeconds(9), (Report(30) with { Times = [.. times, TimeSpan.FromSeconds(9)] }).Time95);
    }

    [Fact]
    public void Access_is_only_proven_if_something_was_returned()
    {
        Assert.True((Report(30) with { Access = new AccessCheck(9, 45, []) }).MeetsAccess);
        Assert.False((Report(30) with { Access = new AccessCheck(9, 0, []) }).MeetsAccess);
        Assert.False((Report(30) with { Access = new AccessCheck(9, 45, ["leak"]) }).MeetsAccess);
    }

    [Fact]
    public void The_test_questions_are_complete()
    {
        var questions = TestQuestions.Load(ProjectPaths.Find().TestQuestions);

        Assert.Equal(30, questions.WithAnswer.Length);
        Assert.All(questions.WithAnswer, question =>
        {
            Assert.NotEmpty(question.AnswerContains);
            Assert.NotEmpty(question.AnswerMustSay);
            Assert.True(questions.MaySee(question.User, question.Document));
            Assert.True(File.Exists(Path.Combine(ProjectPaths.Find().Data, question.Document)));
        });
    }

    private static SearchResult Result(string sourceFile, string text) => new(0.5f, "Title", 1, "1.1", text, "heading", sourceFile, "US");

    private static EvaluationReport Report(int found) => new(
        [.. Enumerable.Range(1, 30).Select(i => new AnswerRank(Question, SearchMode.Hybrid, i <= found ? 5 : null, null))],
        [], [TimeSpan.FromSeconds(1)], new AccessCheck(1, 1, []));
}
