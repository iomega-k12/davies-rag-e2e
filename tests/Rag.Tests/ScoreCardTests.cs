using Rag.Core.Evaluation;

namespace Rag.Tests;

public class ScoreCardTests
{
    [Fact]
    public void The_table_names_missed_targets_and_their_part()
    {
        var output = new StringWriter();
        var card = new ScoreCard(output) { Part = "search" };
        card.Show(true, "Quality: 27 of 30");
        card.Part = "answers";
        card.Show(false, "Honesty:  4 of 5");

        output.GetStringBuilder().Clear();
        card.ShowAll();

        var lines = output.ToString().ReplaceLineEndings("\n").Split('\n');
        Assert.Equal("All targets: 1 of 2 met", lines[0]);
        Assert.Equal("  Met     search      Quality: 27 of 30", lines[2]);
        Assert.Equal("  MISSED  answers     Honesty: 4 of 5", lines[3]);
    }
}
