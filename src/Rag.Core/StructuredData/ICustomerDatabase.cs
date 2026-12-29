namespace Rag.Core.StructuredData;

/// <summary>Runs queries. Tests replace it with a fake.</summary>
/// <exception cref="DatabaseQueryException">Thrown by both methods if the query is wrong.</exception>
/// <exception cref="RagException">Thrown by both methods if the database can't be used.</exception>
public interface ICustomerDatabase
{
    /// <param name="function">One of the seven fixed functions.</param>
    Task<QueryTable> RunAsync(DatabaseAction function, string value, CancellationToken cancel = default);

    /// <param name="sql">Must have passed <see cref="SqlGuard"/>.</param>
    Task<QueryTable> QueryAsync(string sql, CancellationToken cancel = default);
}
