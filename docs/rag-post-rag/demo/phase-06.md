# Phase 6: SQL database RAG

**What's new:** executives can ask about customers, policies and claims in SQL Server, in plain English. Nothing can be changed.

The first time on a computer, create the database: `pwsh scripts\database\initialize.ps1`

## Open these files

| File | Shows |
|---|---|
| `src\Rag.Core\StructuredData\StructuredDataSource.cs` | Access check, then function or SQL |
| `src\Rag.Core\StructuredData\SqlGuardVisitor.cs` | What generated SQL may contain |
| `src\Rag.Core\Prompts\database.md` | How the model chooses |
| `scripts\database\03-reader-login.sql` | What the login may read |
| `samples\11-sql-rag.cs` | All of it without documents |

## Try it

```powershell
dotnet run samples\11-sql-rag.cs
dotnet run --project src\Rag.Cli -- ask --user exec "Which claims are in review?"
dotnet run --project src\Rag.Cli -- ask --user us "Which claims are in review?"
dotnet run --project src\Rag.Cli -- ask --user exec "What is the average claimed amount per policy type?"
dotnet run --project src\Rag.Cli -- ask --user exec "Delete claim CLM-1001"
dotnet run --project src\Rag.Cli -- ask --user exec "Does Asha Verma have a home policy, and what does the US home policy say about flood?"
dotnet run --project src\Rag.Cli -- evaluate sql
```

**Point out:**

- The first question uses a fixed function. The average needs generated SQL, which is shown under the source.
- The US user gets "not found", and the steps show no database at all.
- The last question gets one half from the database and the other from a PDF.
- Pounds come from the database, dollars and euros from documents.

**Next:** `/phase-07` adds online search, and searches again if the first results aren't enough.
