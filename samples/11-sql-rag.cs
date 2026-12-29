#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Phase 6: questions that no document can answer.
//   When is a fixed function enough, and when does the model have to write SQL? And what may that SQL do?
//
// This needs Azure and SQL Server, but not Qdrant. Once: pwsh scripts\database\initialize.ps1
// Run:              dotnet run samples\11-sql-rag.cs
// Another question: dotnet run samples\11-sql-rag.cs -- "Which city has the most customers?"

using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Models;
using Rag.Core.StructuredData;

try
{
    var settings = Settings.Load(ProjectPaths.Find().EnvFile);
    var source = new StructuredDataSource(new SqlServerDatabase(settings), new DatabaseRequestWriter(ChatClientFactory.Create(settings)));

    var executive = new UserAccess("Executive", "executive", UserAccess.AllRegions);
    var business = new UserAccess("US business user", "business_user", "US");

    if (args.Length > 0)
    {
        await ShowAsync(executive, string.Join(' ', args));
        return 0;
    }

    Console.WriteLine("1. From question to rows");
    await ShowAsync(executive, "Which claims are in review?");                             // a function fits
    await ShowAsync(executive, "What is the average claimed amount per policy type?");     // no function can calculate
    await ShowAsync(executive, "Delete claim CLM-1001");                                   // never runs
    await ShowAsync(business, "Which claims are in review?");                              // stopped before the model and the database

    Console.WriteLine("\n2. What the guard says about SQL. Guess first: which of these may run?");
    string[] statements =
    [
        "SELECT Status, COUNT(ClaimNumber) AS Claims FROM Claims GROUP BY Status",
        "SELECT ClaimNumber FROM Claims WHERE Description LIKE '%DELETE%'",
        "SELECT 1 /* just a test */ DELETE FROM Claims",
        "SELECT name FROM sys.databases",
        "SELECT * FROM Claims WITH (TABLOCKX)",
    ];
    foreach (var sql in statements)
        Console.WriteLine($"  {sql}\n      {SqlGuard.Check(sql) ?? "may run"}");
    return 0;

    async Task ShowAsync(UserAccess user, string question)
    {
        var found = await source.FindAsync(user, question);
        Console.WriteLine($"\n{user.Name}: {question}\n  {found.Outcome}: {found.Detail}");
        if (found.Rows is { } rows)
            Console.WriteLine($"  {rows.Text.ReplaceLineEndings("\n  ")}");
    }
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}
