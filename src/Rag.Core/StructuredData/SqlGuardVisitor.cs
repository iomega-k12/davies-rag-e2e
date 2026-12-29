using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace Rag.Core.StructuredData;

/// <summary>Looks at every part of a SELECT and keeps the first problem.</summary>
/// <param name="named">The names that "WITH name AS (...)" gives to queries. They can be used like tables.</param>
internal sealed class SqlGuardVisitor(IReadOnlySet<string> named) : TSqlFragmentVisitor
{
    private static readonly HashSet<string> Tables = new(["Customers", "Policies", "Claims"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Others can tell something about the server, such as SUSER_NAME or OBJECT_DEFINITION.</summary>
    private static readonly HashSet<string> Functions = new(
    [
        "COUNT", "COUNT_BIG", "SUM", "AVG", "MIN", "MAX", "STRING_AGG", "ROW_NUMBER", "RANK", "DENSE_RANK", "LAG", "LEAD",
        "GETDATE", "SYSDATETIME", "DATEADD", "DATEDIFF", "DATEPART", "DATENAME", "YEAR", "MONTH", "DAY", "EOMONTH", "DATEFROMPARTS", "DATETRUNC",
        "ABS", "ROUND", "CEILING", "FLOOR", "ISNULL", "CONCAT", "UPPER", "LOWER", "TRIM", "LTRIM", "RTRIM", "LEN", "SUBSTRING", "REPLACE", "CHARINDEX", "FORMAT",
    ], StringComparer.OrdinalIgnoreCase);

    public string? Problem { get; private set; }

    /// <summary>With the name of a table, it would be unclear which of the two is meant.</summary>
    public override void Visit(CommonTableExpression node)
    {
        if (Tables.Contains(node.ExpressionName.Value))
            Refuse($"Give '{node.ExpressionName.Value}' in WITH another name than a table.");
    }

    public override void Visit(TableReference node)
    {
        if (node is not (NamedTableReference or QueryDerivedTable or InlineDerivedTable or QualifiedJoin or UnqualifiedJoin or JoinParenthesisTableReference))
            Refuse("Only tables, joins and subqueries are allowed after FROM.");
    }

    public override void Visit(NamedTableReference node)
    {
        var name = node.SchemaObject;
        var table = name.BaseIdentifier.Value;
        var isKnown = name.ServerIdentifier is null && name.DatabaseIdentifier is null
            && (name.SchemaIdentifier is null
                ? Tables.Contains(table) || named.Contains(table)
                : name.SchemaIdentifier.Value.Equals("dbo", StringComparison.OrdinalIgnoreCase) && Tables.Contains(table));
        if (!isKnown)
            Refuse($"The table '{table}' isn't allowed. Use only {string.Join(", ", Tables)}.");

        // A hint can lock a table for everyone else.
        if (node.TableHints.Count > 0)
            Refuse("Hints such as WITH (TABLOCKX) aren't allowed.");
    }

    public override void Visit(FunctionCall node)
    {
        if (node.CallTarget is not null || !Functions.Contains(node.FunctionName.Value))
            Refuse($"The function '{node.FunctionName.Value}' isn't allowed.");
    }

    /// <summary>Functions without brackets. CURRENT_USER would tell the login.</summary>
    public override void Visit(ParameterlessCall node)
    {
        if (node.ParameterlessCallType != ParameterlessCallType.CurrentTimestamp)
            Refuse("Only CURRENT_TIMESTAMP is allowed without brackets.");
    }

    public override void Visit(GlobalVariableExpression node) => Refuse($"'{node.Name}' isn't allowed.");

    public override void Visit(VariableReference node) => Refuse("Variables aren't allowed.");

    public override void Visit(OptimizerHint node) => Refuse("OPTION isn't allowed.");

    private void Refuse(string problem) => Problem ??= problem;
}
