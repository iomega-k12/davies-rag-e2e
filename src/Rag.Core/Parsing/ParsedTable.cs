namespace Rag.Core.Parsing;

/// <param name="AfterLine">How many text lines come before the table. This keeps its place in the document.</param>
/// <param name="Columns">Complete column names. "Premium" under "2025" is "2025 / Premium".</param>
public sealed record ParsedTable(int AfterLine, IReadOnlyList<string> Columns, IReadOnlyList<TableRow> Rows);

public sealed record TableRow(int Page, IReadOnlyList<string> Cells);
