using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace Rag.Core.StructuredData;

/// <summary>Decides whether SQL written by a model may run: exactly one SELECT, on the three known tables only.</summary>
/// <remarks>
/// It reads the SQL with Microsoft's own parser. Searching the text for words like DELETE would stop "deleted" in a name, and miss tricks with comments.
/// Everything is refused unless it is listed here, so a new feature of SQL Server isn't allowed by accident.
/// </remarks>
public static class SqlGuard
{
    /// <returns>Null if it may run, otherwise the reason, written for the model.</returns>
    public static string? Check(string sql)
    {
        using var reader = new StringReader(sql);
        var script = new TSql170Parser(initialQuotedIdentifiers: true).Parse(reader, out var errors);
        if (errors.Count > 0)
            return $"This isn't valid SQL: {errors[0].Message}";

        if (script is not TSqlScript { Batches: [{ Statements: [SelectStatement select] }] })
            return "Only exactly one SELECT statement is allowed.";
        if (select.Into is not null)
            return "SELECT INTO isn't allowed.";

        // Collected first, because the parser shows the main query before its WITH.
        var named = select.WithCtesAndXmlNamespaces?.CommonTableExpressions.Select(query => query.ExpressionName.Value) ?? [];
        var visitor = new SqlGuardVisitor(named.ToHashSet(StringComparer.OrdinalIgnoreCase));
        select.Accept(visitor);
        return visitor.Problem;
    }
}
