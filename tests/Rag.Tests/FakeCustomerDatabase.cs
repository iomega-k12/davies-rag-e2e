using Rag.Core.StructuredData;

namespace Rag.Tests;

/// <summary>Stands in for SQL Server: gives the results in order and keeps what it was asked. An exception is thrown.</summary>
internal sealed class FakeCustomerDatabase(params object[] results) : ICustomerDatabase
{
    public List<string> Requests { get; } = [];

    public static QueryTable Claims(params string[] numbers) =>
        QueryTable.Create(["ClaimNumber"], [.. numbers.Select(number => new object?[] { number })]);

    public Task<QueryTable> RunAsync(DatabaseAction function, string value, CancellationToken cancel = default) => Next($"{function} {value}");

    public Task<QueryTable> QueryAsync(string sql, CancellationToken cancel = default) => Next(sql);

    private Task<QueryTable> Next(string request)
    {
        Requests.Add(request);
        return results[Requests.Count - 1] is QueryTable table ? Task.FromResult(table) : Task.FromException<QueryTable>((Exception)results[Requests.Count - 1]);
    }
}
