using Rag.Core.StructuredData;

namespace Rag.Core.Evaluation;

/// <summary>Passes everything on and counts it. "No call for a business user" can then be measured, not only assumed.</summary>
public sealed class CountingDatabase(ICustomerDatabase database) : ICustomerDatabase
{
    private int _calls;

    public int Calls => _calls;

    public Task<QueryTable> RunAsync(DatabaseAction function, string value, CancellationToken cancel = default)
    {
        Interlocked.Increment(ref _calls);
        return database.RunAsync(function, value, cancel);
    }

    public Task<QueryTable> QueryAsync(string sql, CancellationToken cancel = default)
    {
        Interlocked.Increment(ref _calls);
        return database.QueryAsync(sql, cancel);
    }
}
