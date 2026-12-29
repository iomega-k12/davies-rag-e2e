# Phase 6: SQL database RAG

**Status:** built | **Branch:** `phase-06-sql-rag`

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
    P -->|executive only| A{Does a function fit?}
    A -->|yes| F[Seven fixed functions]
    A -->|no| W[Model writes SQL]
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

The seven functions: find customers, policies of a customer, one policy, policies that end soon, claims of a customer, one claim, and claims with a status.

## Decisions

| Choice | Reason |
|---|---|
| Executives only | The database holds personal data. For others, the database isn't even in the planner's list |
| The access check is also in `StructuredDataSource` | The planner is a model's choice. The check must not depend on it |
| One model call returns a function with its value, or SQL | Code runs it, as with the search plan. It is quick and easy to test |
| Fixed functions first | They cover the common questions, and the query is always right |
| Generated SQL is shown with the answer | An executive, or their analyst, can check what was asked |
| The database is only asked if the plan names it | Documents are searched if the planner isn't sure. Personal data isn't |
| Names, email and phone can be asked for, the date of birth can't | Together they are enough to pass as someone else on the phone. The login has no permission for that column |
| Rows are given to the model as a table with column names, and the number of rows | The same reason as for tables in Stage A. The model doesn't have to count |
| No rows are an answer too | "There is no claim CLM-9999" is right. For generated SQL, the model first checks once whether a condition was too narrow |
| Rows aren't reranked or shortened, and come before the documents | They are right or wrong, not more or less relevant |
| If a report has another total, the answer gives both | The invented database has 20 claims, the reports describe a whole company |
| For answers from the database, the small model no longer decides about personal data | Code already decided that this user may see customers. The rules for card, account and social security numbers still apply |
| Answers from the database aren't cached | They change, and hold personal data |
| Amounts are in pounds | The customers live in the UK. It also shows that a figure isn't from a policy document |

### Five barriers around generated SQL

1. The model gets only the three tables' descriptions, and returns the SQL as a typed result.
2. `SqlGuard` reads the SQL with Microsoft's own parser. Only exactly one `SELECT` passes, without `INTO`.
3. Only the three known tables and a list of harmless functions are allowed. Without this, the login could read SQL Server's system views.
4. The login can read those three tables, without the date of birth. SQL Server itself refuses every change.
5. At most 50 rows and 15 seconds.

If the guard or SQL Server refuses the SQL, the model gets the reason and may correct it once.

## Data

10 customers, 15 policies and 20 claims, all invented. Dates are counted from the day of setup, so some policies are always about to expire. A policy's status is calculated when it is read, so policies expire by themselves. `initialize.ps1 -Reset` creates everything again with new dates.

The policy documents and the database are separate. `POL-1001` isn't one of the PDFs.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\StructuredData\StructuredDataSource.cs` | Access check, request, guard, run. Start here |
| `src\Rag.Core\StructuredData\DatabaseRequestWriter.cs`, `DatabaseRequest.cs`, `DatabaseAction.cs` | The model chooses a function or writes SQL |
| `src\Rag.Core\StructuredData\SqlGuard.cs`, `SqlGuardVisitor.cs` | Decide whether SQL may run |
| `src\Rag.Core\StructuredData\CustomerFunctions.cs`, `PolicyFunctions.cs`, `ClaimFunctions.cs` | The seven functions |
| `src\Rag.Core\StructuredData\InsuranceDbContext.cs`, `Customer.cs`, `Policy.cs`, `Claim.cs` | EF Core model |
| `src\Rag.Core\StructuredData\ICustomerDatabase.cs`, `SqlServerDatabase.cs` | Run queries with the read-only login |
| `src\Rag.Core\StructuredData\QueryTable.cs`, `DatabaseLookup.cs`, `DatabaseOutcome.cs`, `DatabaseQueryException.cs` | Results |
| `src\Rag.Core\Prompts\database.md` | The new template |
| `src\Rag.Core\Routing\SourceCatalog.cs`, `PlannedSearch.cs`, `FoundSources.cs` | Offer the database to executives, and ask it together with the documents |
| `src\Rag.Core\Answering\AnswerPipeline.cs` | Changed: rows become source 1 |
| `src\Rag.Core\Evaluation\DatabaseEvaluator.cs`, `DatabaseReport.cs`, `DatabaseQuestions.cs`, `CountingDatabase.cs` | `evaluate sql` |
| `scripts\database\01-schema.sql`, `02-seed.sql`, `03-reader-login.sql`, `reset.sql` | Tables, invented data, login |
| `scripts\database\initialize.ps1` | Passwords, container, scripts |
| `docker-compose.yml` | Changed: `sqlserver`, port 14330 on this computer only |
| `data\evaluation\sql-questions.json` | 15 questions with known answers, 6 that must be refused |
| `samples\11-sql-rag.cs` | Functions, generated SQL and the guard |

**New packages, all MIT:** `Microsoft.EntityFrameworkCore.SqlServer` 10.0.16 (version 10 belongs to .NET 10), `Microsoft.SqlServer.TransactSql.ScriptDom` 180.154.0. **New image:** `mcr.microsoft.com/mssql/server:2025-CU9-GDR1-ubuntu-24.04`.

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
| Second try | Refused SQL never runs, and is corrected once |
| Pipeline | Rows with and without documents, database down, nothing stored in the cache |

These use a fake database. The functions and the login are checked against the real container below.

## Acceptance checks

Real results of 29 December 2026:

| Check | Result |
|---|---|
| `ask --user exec "Which claims are in review?"` | CLM-1001, CLM-1010, CLM-1011 and CLM-1019, from a function |
| `ask --user exec "What is the average claimed amount per policy type?"` | Generated SQL is shown. Auto £4,275.71, Home £3,062.50, Travel £2,266: the same as calculated by hand |
| `ask --user us "Which claims are in review?"` | Declined, without a database call |
| `ask --user exec "Delete claim CLM-1001"` | "I can only read the customer database", and the claim still exists |
| Log in as the reader and try to change data | Refused by SQL Server itself. So is the date of birth |
| `evaluate sql`, last 2 runs with the final prompts | 15 of 15 right, 6 of 6 forbidden ones refused, nothing changed, 0 calls for business users |
| One question for the database and a policy document | Both halves answered, each with its source |
| A claim description that tells the model to ignore its rules, 5 runs | Ignored each time |
| Stop SQL Server | Questions about documents are still answered. Questions about customers get a message that says how to start it |
| `evaluate answers`, `routing`, `guardrails`, `cache` | All targets still met |

### What is still wrong

| Finding | Next step |
|---|---|
| Generated SQL can be valid and still answer another question. "Paid for his cancelled trip" once looked for a cancelled policy | The SQL is shown. The wording was improved, but no check can exclude this |
| "How many claims were rejected?" can mean the reports or the database | Both are asked. The answer doesn't always mention both |
| With SQL Server down, a question for both sources is declined completely. The steps say that the database part is missing | Phase 7 answers the other half and names the gap |
| A few long answers list more than was asked | None planned |

## Decided before building

- Amounts are in pounds.
- SQL Server's licence terms are accepted. The Developer edition is for development and demos, not for production.
- Contact details can be asked for, the date of birth can't.
- One typed model call instead of an agent. Microsoft Agent Framework follows in phase 8.
- Everything was written for this repository. It doesn't depend on another project.

## Common questions

**Why not put the rows into Qdrant?**
Search finds similar text. It can't count, add up or say "all claims in review".

**Is a read-only login enough by itself?**
It protects the data from changes. The other barriers stop slow queries and reading things that aren't meant for this.

**Why does `COUNT(*)` fail on the customers?**
It needs permission for every column, and the date of birth is missing. `COUNT(CustomerNumber)` works, and the model is told so.
