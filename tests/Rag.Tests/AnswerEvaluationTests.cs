using Rag.Core.Answering;
using Rag.Core.Evaluation;

namespace Rag.Tests;

public class AnswerEvaluationTests
{
    [Theory]
    [InlineData("Up to $1,500 [1].", "$1,500", true)]
    [InlineData("Call 1\u2011800\u2011555\u20110142.", "1-800-555-0142", true)]   // special hyphens
    [InlineData("within 60\u00A0days", "60 days", true)]                          // special space
    [InlineData("It is $1,500.", "$1,500", true)]
    [InlineData("They saved $19m [2].", "$19 million", true)]
    [InlineData("They saved $19.", "$19 million", false)]
    [InlineData("The ratio is 82.8%.", "8%", false)]
    [InlineData("Up to $15,000", "$15", false)]
    [InlineData("Up to $1,500.50", "$1,500", false)]
    [InlineData("In 1930", "30", false)]
    public void Figures_are_found_only_as_a_whole(string answer, string expected, bool found) =>
        Assert.Equal(found, AnswerEvaluator.Says(answer, expected));

    [Theory]
    [InlineData("us-policies/us-home.pdf", "$1,500 [1]", true)]
    [InlineData("us-policies/us-home-2009.pdf", "$1,500 [1]", false)]
    [InlineData("us-policies/us-home.pdf", "$2,000 [1]", false)]
    public void An_answer_needs_the_right_figure_and_the_right_source(string file, string text, bool right)
    {
        var question = new AnsweredQuestion("Ring stolen?", "us", "us-policies/us-home.pdf", ["$1,500"], ["$1,500"]);
        var answer = new Answer(true, text, [new Source(1, FakeDocumentSearch.Chunk("Text", file: file))]);

        Assert.Equal(right, AnswerEvaluator.Judge(question, answer).IsRight);
    }
}
