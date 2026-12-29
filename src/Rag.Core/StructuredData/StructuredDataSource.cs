using Rag.Core.Access;
using Rag.Core.Search;

namespace Rag.Core.StructuredData;

/// <summary>Answers a question from the customer database. The only way to it, so also the only place for the access check.</summary>
public sealed class StructuredDataSource(ICustomerDatabase database, DatabaseRequestWriter writer)
{
    /// <summary>How the source is called in an answer.</summary>
    public const string Title = "Customer database";

    private const int Attempts = 2;

    /// <summary>A condition that is too narrow looks the same as "there is no such claim". That would be a wrong answer.</summary>
    private const string NothingFound =
        "It ran, but found 0 rows. If the question names one customer, policy or claim, a condition may be too narrow, such as a word "
        + "that means something else in the table. Then select all policies or claims of that one, with status and amounts. "
        + "If the question names none of these, 0 rows is the right result: give exactly the same request again.";

    /// <summary>Checks the user, lets the model choose a function or write SQL, checks that too, and runs it.</summary>
    /// <param name="question">Complete without the chat before it.</param>
    /// <exception cref="RagException">The database can't be used.</exception>
    public async Task<DatabaseLookup> FindAsync(UserAccess user, string question, CancellationToken cancel = default)
    {
        // The planner never offers the database to others. This check doesn't rely on that.
        if (!AccessRules.MaySeeCustomers(user))
            return new DatabaseLookup(DatabaseOutcome.NoAccess, null, "not allowed for this user");

        (DatabaseRequest, string)? first = null;
        DatabaseLookup? empty = null;
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            var request = await writer.WriteAsync(question, first, cancel);
            switch (request?.Action)
            {
                case null: continue;
                case DatabaseAction.Change or DatabaseAction.Impossible when empty is not null: return empty;
                case DatabaseAction.Change: return new DatabaseLookup(DatabaseOutcome.ChangeRefused, null, "read only, nothing was changed");
                case DatabaseAction.Impossible: return new DatabaseLookup(DatabaseOutcome.NoAnswer, null, "holds nothing about this");
            }

            try
            {
                var table = await RunAsync(request, cancel);
                var again = attempt > 1 ? ", second try" : "";
                var found = new DatabaseLookup(DatabaseOutcome.Found, ToSource(request, table),
                    $"{request.Describe()}, {(table.IsCut ? "more than " : "")}{table.Rows.Count} {(table.Rows.Count == 1 ? "row" : "rows")}{again}");
                if (table.Rows.Count > 0 || request.Action != DatabaseAction.Query || attempt == Attempts)
                    return found;
                (empty, first) = (found, (request, NothingFound));
            }
            catch (DatabaseQueryException ex)
            {
                first = (request, ex.Message);
            }
        }
        return empty ?? new DatabaseLookup(DatabaseOutcome.NoAnswer, null, "no working query found");
    }

    private Task<QueryTable> RunAsync(DatabaseRequest request, CancellationToken cancel)
    {
        if (request.Action == DatabaseAction.Query)
        {
            return SqlGuard.Check(request.Sql) is { } problem
                ? throw new DatabaseQueryException(problem)
                : database.QueryAsync(request.Sql, cancel);
        }
        return request.Value.Length > 0
            ? database.RunAsync(request.Action, request.Value, cancel)
            : throw new DatabaseQueryException("This function needs a value.");
    }

    /// <summary>From here on, the rows are a source like any other: numbered, cited and checked.</summary>
    private static SearchResult ToSource(DatabaseRequest request, QueryTable table)
    {
        var asked = request.Action == DatabaseAction.Query ? request.Sql : request.Describe();
        return new SearchResult(
            Score: float.MaxValue, Title, Page: 0, Section: request.Describe(),
            Text: $"Asked: {asked}\nAmounts are in pounds (£). (none) means that there is no value yet: not paid, or not cancelled.\n{table.ToText()}",
            ChunkStrategy: SearchResult.DatabaseStrategy, SourceFile: "", Region: "Global")
        {
            Sql = request.Action == DatabaseAction.Query ? request.Sql : null,
            Table = table,
        };
    }
}
