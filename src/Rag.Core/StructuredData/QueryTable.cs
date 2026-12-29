using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Rag.Core.StructuredData;

/// <summary>The rows of a query as text, with the names of the columns.</summary>
/// <param name="IsCut">There are more rows than <see cref="MaximumRows"/>.</param>
public sealed record QueryTable(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, bool IsCut)
{
    public const int MaximumRows = 50;

    private const int LongestCell = 200;

    /// <summary>Formats the values. One row more than the limit shows that there are more.</summary>
    public static QueryTable Create(IReadOnlyList<string> columns, IReadOnlyList<object?[]> rows) =>
        new(columns, [.. rows.Take(MaximumRows).Select(row => row.Select(Format).ToList())], rows.Count > MaximumRows);

    internal static async Task<QueryTable> ReadAsync<T>(IQueryable<T> query, CancellationToken cancel) where T : class
    {
        var rows = await query.Take(MaximumRows + 1).ToListAsync(cancel);
        var columns = typeof(T).GetProperties();
        return Create([.. columns.Select(column => column.Name)], [.. rows.Select(row => columns.Select(column => column.GetValue(row)).ToArray())]);
    }

    /// <summary>One line per row. The number of rows is there too, so the model needn't count.</summary>
    public string ToText()
    {
        if (Rows.Count == 0)
            return "0 rows: nothing in the database fits.";

        var count = IsCut ? $"Only the first {Rows.Count} rows. There are more." : $"{Rows.Count} {(Rows.Count == 1 ? "row" : "rows")}. This is the complete result: there are no others.";
        return string.Join('\n', [count, Line(Columns), .. Rows.Select(Line)]);
    }

    private static string Line(IReadOnlyList<string> cells) => $"| {string.Join(" | ", cells)} |";

    /// <summary>The check for figures compares text, so a value looks the way an answer would write it.</summary>
    private static string Format(object? value)
    {
        var text = value switch
        {
            null or DBNull => "(none)",
            DateOnly date => date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture),
            DateTime date => date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture),
            decimal or double or float => FormatNumber(Convert.ToDecimal(value, CultureInfo.InvariantCulture)),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
        };
        text = text.ReplaceLineEndings(" ").Replace('|', '/');
        return text.Length > LongestCell ? $"{text[..LongestCell]}..." : text;
    }

    private static string FormatNumber(decimal number)
    {
        number = Math.Round(number, 2, MidpointRounding.AwayFromZero);
        return number.ToString(number == Math.Truncate(number) ? "0" : "0.00", CultureInfo.InvariantCulture);
    }
}
