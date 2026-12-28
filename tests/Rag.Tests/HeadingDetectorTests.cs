using Rag.Core.Chunking;
using Rag.Core.Parsing;

namespace Rag.Tests;

public class HeadingDetectorTests
{
    private const double Body = 10.5;

    [Theory]
    [InlineData("4 Events we cover", 16, true, 1)]
    [InlineData("4.2 Water damage", 12.5, true, 2)]
    [InlineData("4.2 Water damage", 12.5, false, 2)] // larger, not bold
    [InlineData("4.2 Water damage", 10.5, true, 2)]  // bold, not larger
    public void Finds_a_numbered_line_that_stands_out(string text, double size, bool bold, int level) =>
        Assert.Equal(new Heading(text, level), HeadingDetector.Detect(Line(text, size, bold), Body));

    [Theory]
    [InlineData("1. Call the police", 10.5, false)]             // item in a numbered list
    [InlineData("Important information", 10.5, true)]           // bold, but no number
    [InlineData("Northwind Mutual Home Insurance", 26, true)]   // cover title
    [InlineData("30 days after the loss", 10.5, true)]          // number that isn't a section number
    public void Ignores_other_lines(string text, double size, bool bold) =>
        Assert.Null(HeadingDetector.Detect(Line(text, size, bold), Body));

    private static TextLine Line(string text, double size, bool bold) => new(text, 1, size, bold, true);
}
