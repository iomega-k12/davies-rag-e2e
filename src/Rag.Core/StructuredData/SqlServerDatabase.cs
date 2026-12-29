using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rag.Core.Configuration;

namespace Rag.Core.StructuredData;

/// <summary>The customer database in SQL Server, always with the read-only login.</summary>
public sealed class SqlServerDatabase(Settings settings) : ICustomerDatabase
{
    private const int TimeLimitSeconds = 15;
    private const int TimeoutError = -2;

    /// <summary>Wrong password, and no such database: both mean that the setup is missing.</summary>
    private static readonly int[] SetupErrors = [18456, 4060];

    /// <summary>From this severity on, the connection or the server has a problem.</summary>
    private const byte ConnectionProblem = 17;

    public Task<QueryTable> RunAsync(DatabaseAction function, string value, CancellationToken cancel = default) => TryAsync(async () =>
    {
        var options = new DbContextOptionsBuilder<InsuranceDbContext>()
            .UseSqlServer(ConnectionString(), server => server.CommandTimeout(TimeLimitSeconds))
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking).Options;
        await using var database = new InsuranceDbContext(options);
        return await (function switch
        {
            DatabaseAction.FindCustomers => CustomerFunctions.FindAsync(database, value, cancel),
            DatabaseAction.PoliciesOfCustomer => PolicyFunctions.OfCustomerAsync(database, value, cancel),
            DatabaseAction.ShowPolicy => PolicyFunctions.ShowAsync(database, value, cancel),
            DatabaseAction.PoliciesEndingSoon => PolicyFunctions.EndingSoonAsync(database, value, cancel),
            DatabaseAction.ClaimsOfCustomer => ClaimFunctions.OfCustomerAsync(database, value, cancel),
            DatabaseAction.ShowClaim => ClaimFunctions.ShowAsync(database, value, cancel),
            DatabaseAction.ClaimsWithStatus => ClaimFunctions.WithStatusAsync(database, value, cancel),
            _ => throw new ArgumentOutOfRangeException(nameof(function), function, "This isn't a function."),
        });
    }, cancel);

    public Task<QueryTable> QueryAsync(string sql, CancellationToken cancel = default) => TryAsync(async () =>
    {
        await using var connection = new SqlConnection(ConnectionString());
        await connection.OpenAsync(cancel);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = TimeLimitSeconds };
        await using var reader = await command.ExecuteReaderAsync(cancel);

        var rows = new List<object?[]>();
        while (rows.Count <= QueryTable.MaximumRows && await reader.ReadAsync(cancel))
        {
            var row = new object[reader.FieldCount];
            reader.GetValues(row);
            rows.Add(row);
        }
        // Otherwise closing the reader waits for all the other rows.
        command.Cancel();
        return QueryTable.Create([.. Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)], rows);
    }, cancel);

    private string ConnectionString() => new SqlConnectionStringBuilder
    {
        DataSource = $"{settings.SqlHost},{settings.SqlPort}",
        InitialCatalog = "InsuranceDb",
        UserID = "rag_reader",
        Password = settings.SqlReaderPassword,
        // The container signs its own certificate. A real server needs a trusted one, and then this line must go.
        TrustServerCertificate = true,
        ConnectTimeout = 5,
        ConnectRetryCount = 0,
        ApplicationName = "Enterprise RAG",
    }.ConnectionString;

    private static async Task<QueryTable> TryAsync(Func<Task<QueryTable>> read, CancellationToken cancel)
    {
        try
        {
            return await read();
        }
        catch (Exception) when (cancel.IsCancellationRequested)
        {
            // SqlClient reports a cancelled query as an error of its own.
            throw new OperationCanceledException(cancel);
        }
        catch (Exception ex) when (FindSqlError(ex) is { } error)
        {
            if (error.Number == TimeoutError && error.Class < ConnectionProblem)
                throw new DatabaseQueryException($"The query took longer than {TimeLimitSeconds} seconds.", ex);
            if (error.Class >= ConnectionProblem || SetupErrors.Contains(error.Number))
                throw new RagException("Can't use the customer database. Start it with: docker compose up -d\nThe first time, run: pwsh scripts\\database\\initialize.ps1", ex);
            throw new DatabaseQueryException(error.Message, ex);
        }
    }

    /// <summary>EF Core puts some errors of SQL Server inside its own.</summary>
    private static SqlException? FindSqlError(Exception? error) =>
        error is null ? null : error as SqlException ?? FindSqlError(error.InnerException);
}
