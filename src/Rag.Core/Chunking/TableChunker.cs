using Rag.Core.Parsing;

namespace Rag.Core.Chunking;

/// <summary>Writes a table as text, one line per row, with the column name beside every figure.</summary>
/// <remarks>"Collision | Limit: $50,000 | Deductible: $500" still makes sense when the row is read alone.</remarks>
public static class TableChunker
{
    public const string Strategy = "table";

    /// <param name="start">The headings above the table. They are repeated in every chunk, and so is the title.</param>
    /// <returns>Page and text of each chunk. A long table is split between rows, never inside one.</returns>
    public static IEnumerable<(int Page, string Text)> Split(ParsedTable table, string start, string title)
    {
        var rows = new List<string>();
        var page = 0;
        var count = 0;

        foreach (var row in table.Rows)
        {
            var text = Describe(row, table.Columns);
            var words = text.Split(' ').Length;
            if (rows.Count > 0 && count + words > HeadingChunker.MaxWords)
            {
                yield return (page, Join());
                rows.Clear();
                count = 0;
            }
            if (rows.Count == 0)
                page = row.Page;
            rows.Add(text);
            count += words;
        }

        if (rows.Count > 0)
            yield return (page, Join());

        string Join() => string.Concat(start, start.Length == 0 ? "" : "\n", title.Length == 0 ? "" : title + "\n", string.Join('\n', rows));
    }

    /// <summary>The first cell names the row, so it needs no column name. Empty cells are left out.</summary>
    private static string Describe(TableRow row, IReadOnlyList<string> columns) => string.Join(" | ", row.Cells
        .Select((cell, i) => (Cell: cell, Column: columns[i], IsLabel: i == 0))
        .Where(item => item.Cell.Length > 0)
        .Select(item => item.IsLabel || item.Column.Length == 0 ? item.Cell : $"{item.Column}: {item.Cell}"));
}
