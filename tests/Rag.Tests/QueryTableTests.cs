using Rag.Core.StructuredData;

namespace Rag.Tests;

public class QueryTableTests
{
    [Fact]
    public void Values_look_as_an_answer_would_write_them()
    {
        var table = QueryTable.Create(["A", "B", "C", "D", "E", "F"],
            [[4200.00m, 4275.714285m, new DateOnly(2026, 3, 5), new DateTime(2026, 12, 31), DBNull.Value, "a | b\nc"]]);

        Assert.Equal(["4200", "4275.71", "March 5, 2026", "December 31, 2026", "(none)", "a / b c"], table.Rows[0]);
        Assert.Equal("1 row. This is the complete result: there are no others.\n| A | B | C | D | E | F |\n| 4200 | 4275.71 | March 5, 2026 | December 31, 2026 | (none) | a / b c |", table.ToText());
    }

    [Theory]
    [InlineData(50, false, "50 rows.")]
    [InlineData(51, true, "Only the first 50 rows. There are more.")]
    public void Row_51_is_cut_and_the_text_says_so(int rows, bool isCut, string text)
    {
        var table = QueryTable.Create(["N"], [.. Enumerable.Range(1, rows).Select(number => new object?[] { number })]);

        Assert.Equal((50, isCut), (table.Rows.Count, table.IsCut));
        Assert.StartsWith(text, table.ToText());
    }

    [Fact]
    public void No_rows_are_a_clear_result() => Assert.StartsWith("0 rows", QueryTable.Create(["N"], []).ToText());
}
