using Rag.Core.Generation;

namespace Rag.Tests;

public class FigureCheckerTests
{
    private static readonly DocumentOutline Outline = new(
        "Report", "Northwind Mutual", "report", "Write plainly.", "Letter", "financial",
        ["Premium: $2,400 million, up 6%.", "Optional cover AU-110."],
        [
            new OutlineChapter("1", "Results",
            [
                new OutlineSection("1.1", "Claims", "", 50, [], [new OutlineTable("Claims", ["Product", "Paid"], [["Home", "$630m"]])]),
            ]),
        ], "auto", "AU-100");

    [Theory]
    [InlineData("Premium was $2,400 million, up 6%.")]
    [InlineData("Premium was $2,400m, up 6 percent.")] // the same figures, written differently
    [InlineData("Home claims cost $630 million.")]     // from a table
    [InlineData("Add AU-110 to AU-100.")]
    [InlineData("Report it within 30 days.")]          // time limits aren't checked
    public void Accepts_figures_from_the_outline(string text) =>
        Assert.Empty(FigureChecker.FindUnknown(text, Outline));

    [Theory]
    [InlineData("Premium was $2,500 million.", "$2,500 million")]
    [InlineData("Premium was $2,400.", "$2,400")]
    [InlineData("Premium was €2,400 million.", "€2,400 million")]
    [InlineData("It grew 6.5%.", "6.5%")]
    [InlineData("Add AU-120.", "AU-120")]
    public void Finds_invented_figures(string text, string expected) =>
        Assert.Equal([expected], FigureChecker.FindUnknown(text, Outline));
}
