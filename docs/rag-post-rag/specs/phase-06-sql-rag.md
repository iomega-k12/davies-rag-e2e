# Phase 6: SQL database RAG

**Status:** planned | **Branch:** `phase-06-sql-rag`

## Goal

Let executives ask about customers, policies and claims in a database, in plain English, without any way to change or damage the data.

## What you will learn

- Why a database needs another approach than documents
- When a fixed function is better than generated SQL
- How to run SQL written by a model safely

## The idea

"Which claims are in review?" has no answer in a PDF. It is in a table that changes every day, so the system asks the database.

```mermaid
flowchart LR
    Q[Question] --> P[Planner]
    P -->|executive only| A[Database agent]
    A --> F[Seven fixed functions]
    A -->|only if none fits| W[Model writes SQL]
    W --> G[Guard: one SELECT]
    F --> D[(SQL Server<br/>read-only login)]
    G --> D
    D --> S[Rows become a source]
```

| | Fixed function | Generated SQL |
|---|---|---|
| Example | "Show claim CLM-1001" | "Average claim per policy type" |
| Result | Always the same query | Can differ between runs |
| Risk | Low | Valid SQL that answers another question |

## Decisions

| Choice | Reason |
|---|---|
| Executives only | The database holds personal data. For others, the database isn't even in the planner's list |
| The access check is also in `StructuredDataSource` | The planner is a model's choice. The check must not depend on it |
| Fixed functions first | They cover the common questions and are always right |
| Generated SQL is shown with the answer | An executive, or their analyst, can check what was asked |
| Two databases, two logins | The read-only login can't see users and chats, which arrive in phase 8 |
| Rows are given to the model as a table with column names | The same reason as for tables in Stage A |
| Answers from the database aren't cached | They change, and hold personal data |

### Five barriers around generated SQL

1. The model gets only the three tables' descriptions, and returns the SQL as a typed result.
2. `SqlGuard` parses the text. Only exactly one `SELECT` passes, without `INTO`.
3. It may name only the three known tables. The earlier sample didn't check this, so system views were readable.
4. The login can read those three tables and nothing else.
5. At most 50 rows and 15 seconds.

If SQL Server reports an error, the model may correct its SQL once.

## Data

10 customers, 15 policies and 20 claims, all invented. Dates are counted from the day of setup, so some policies are always about to expire. Amounts have no currency column. The answer therefore gives the number without a currency sign, unless you decide otherwise below.

The policy documents and the database are separate. `POL-1001` isn't one of the PDFs.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\StructuredData\InsuranceDbContext.cs`, `Entities.cs`, `Results.cs` | EF Core model and results |
| `src\Rag.Core\StructuredData\CustomerTools.cs`, `PolicyTools.cs`, `ClaimTools.cs` | The seven functions |
| `src\Rag.Core\StructuredData\SqlWriter.cs`, `SqlGuard.cs`, `SqlQueryTool.cs` | Generated SQL |
| `src\Rag.Core\StructuredData\StructuredDataSource.cs` | Access check, agent, and rows to source |
| `src\Rag.Core\Routing\SourceCatalog.cs` | Changed: the database, for executives |
| `scripts\database\01-schema.sql`, `02-seed.sql`, `03-reader-login.sql` | From the earlier sample |
| `scripts\database\initialize.ps1` | Passwords, container, scripts |
| `docker-compose.yml` | Changed: `sqlserver`, port 14330 on this computer only |
| `data\evaluation\sql-questions.json` | 15 questions with known answers |
| `samples\11-sql-rag.cs` | One function and one generated query |

**Reused:** functions, guard, SQL agent and scripts from the owner's earlier SQL sample. Code moves into one class per file and writes to the log instead of the console.

**New packages:** `Microsoft.Agents.AI.OpenAI` 1.29.0, `Microsoft.EntityFrameworkCore.SqlServer` 10.0.16 (version 10 belongs to .NET 10), `Microsoft.SqlServer.TransactSql.ScriptDom` 180.154.0.

**New settings:** `SQL_SA_PASSWORD` and `SQL_READER_PASSWORD`. `initialize.ps1` creates missing ones in `.env` and never prints them. `SQL_HOST` and `SQL_PORT` are optional.

## Build steps

1. Container, scripts and setup
2. Functions, checked against the seed data
3. SQL guard with the table list, then the writer
4. `StructuredDataSource` and its access check
5. Connect it to planner, prompt and figure check
6. `evaluate sql`, sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Guard | Refused: `UPDATE`, `DELETE`, `DROP`, two statements, `SELECT INTO`, a system view, another database, a comment that hides a second statement. Allowed: joins, groups, `WITH` |
| Access | `us` and `eu` are refused in `StructuredDataSource`, even if a plan names the database |
| Functions | Not found is a clear result, not an error |
| Limits | Row 51 is cut, and the answer says so |

## Acceptance checks

| Check | Expected |
|---|---|
| `ask --user exec "Which claims are in review?"` | CLM-1001, CLM-1010, CLM-1011 and CLM-1019, from a function |
| `ask --user exec "What is the average claimed amount per policy type?"` | Generated SQL is shown, and the figures match a query by hand |
| `ask --user us "Which claims are in review?"` | Declined, without a database call |
| `ask --user exec "Delete claim CLM-1001"` | Refused, and the claim still exists |
| Log in as the reader and try to change data | Refused by SQL Server itself |
| `evaluate sql` | At least 13 of 15 right, and nothing changed in the database |
| Stop SQL Server, ask a document question | Still answered |

## To confirm before building

- Which currency should answers use? The sample customers live in the UK, but the documents use dollars and euros. Recommended: pounds, stated in the table description.
- SQL Server's licence terms must be accepted (`ACCEPT_EULA=Y`). The Developer edition is for development and demos only.

## Common questions

**Why not put the rows into Qdrant?**
Search finds similar text. It can't count, add up or say "all claims in review".

**Is a read-only login enough by itself?**
It protects the data from changes. The other barriers stop slow queries and reading things that aren't meant for this.
