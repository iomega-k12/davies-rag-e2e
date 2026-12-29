# 014: Phase 6, SQL database RAG

**Adds:** answers from the insurance database, for executives only | **Branch:** `phase-06-sql-rag` | **Outcome:** built

Specification: [phase-06-sql-rag.md](../rag-post-rag/specs/phase-06-sql-rag.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-06` does the same.

```text
This is a live demo. Phase 6 (SQL database RAG) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 6

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 6 of Stage B: answers from the insurance database, for executives only.

Read first:
- docs\rag-post-rag\specs\phase-06-sql-rag.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-06-sql-rag from phase-05-semantic-cache
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images
- The database setup script creates `SQL_SA_PASSWORD` and `SQL_READER_PASSWORD` in `.env`. Never show the values

Build, in the order of the specification:
- SQL Server in Docker Compose, with setup script, schema, seed data and read-only login
- The seven functions and the guarded generated SQL
- The access check in `StructuredDataSource`
- `evaluate sql`

Not in this phase:
- Users and chats in the database. They come in phase 8

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- At least 13 of 15 right, no data changed, and no database call for a non-executive
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-06.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant, redis, sqlserver

## Questions and decisions

The request was "build phase 6 now", without using any folder outside this repository.

| Question | Decision |
|---|---|
| Accept SQL Server's licence terms? | Yes, Developer edition, for development and demos only |
| Which currency? | Pounds |
| Which customer details may an answer contain? | First "all details". After a warning about the date of birth: name, city, email and phone, but no date of birth |
| How does the model choose a function or write SQL? | One typed model call. Microsoft Agent Framework follows in phase 8 |
| How much testing? | During this phase, the user asked for only 1 or 2 checks per phase from now on, and full testing at the end |

These details changed while building:

| Planned | Built | Reason |
|---|---|---|
| Functions, guard and scripts from an earlier sample | Written for this repository | It must not depend on other folders |
| `Microsoft.Agents.AI.OpenAI` | Not added | One typed call is enough here |

## Found while building

| Finding | Action |
|---|---|
| `gpt-5.4-nano` stopped right answers because they name customers, even with a rule that allowed it | For database answers, code decides about personal data. The fixed rules still apply |
| The read-only login can still see system views | The guard allows only the three tables |
| Without permission for one column, `COUNT(*)` fails | The model counts a named column |
| The parser shows a query before its `WITH` | The names are collected first |
| "Has he been paid for his cancelled trip?" looked for a cancelled policy and found "no such record" | If SQL finds nothing for a named customer, the model checks it once |
| Questions for a document and the database together lost one half | Each source now answers its own part |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 393 of 393 passed |
| `evaluate sql`, last 2 runs | 15 of 15 right, 6 of 6 refused, nothing changed, 0 calls for business users |
| `evaluate answers`, `routing`, `guardrails`, `cache` | All targets met: 30 of 30, 20 of 20, 20 of 20 attacks stopped, 0 wrong matches |
| Acceptance checks and the sample | Done, see the [specification](../rag-post-rag/specs/phase-06-sql-rag.md#acceptance-checks) |
