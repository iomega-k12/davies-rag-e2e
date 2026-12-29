# 015: Phase 7, Agentic federation

**Adds:** online search, combined sources and the agentic loop | **Branch:** `phase-07-agentic-federation` | **Outcome:** built

Specification: [phase-07-agentic-federation.md](../rag-post-rag/specs/phase-07-agentic-federation.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-07` does the same.

```text
This is a live demo. Phase 7 (Agentic federation) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 7

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 7 of Stage B: online search, combined sources and the agentic loop.

Read first:
- docs\rag-post-rag\specs\phase-07-agentic-federation.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-07-agentic-federation from phase-06-sql-rag
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images
- These setting names must be in `.env`: `SERPER_API_KEY`. Check names only, never show values

Build, in the order of the specification:
- One interface for documents, database and online search
- The query cleaner, finished and tested before the first real online call
- The Serper client
- The check for enough results, with at most 3 rounds
- `--no-web` and `evaluate federation`

Not in this phase:
- Opening web pages. Only titles and previews are used

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- All needed sources used for at least 8 of 10 questions, and no private detail sent
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-07.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant, redis, sqlserver

## Questions and decisions

The request was "build phase 7 now". Testing stays short in each phase, with a full test at the end.

| Question | Decision |
|---|---|
| When may the system search online? | Only if the user asks. After a warning that a question about GDPR then finds nothing: a declined answer adds a hint |
| Who may search online? | All three users |
| How many paid searches while building? | At most 15. 8 were used |

These details changed while building:

| Planned | Built | Reason |
|---|---|---|
| The planner chooses online search | A pattern in code looks for the user's wish | Then no model can send anything by itself |
| Online search in every round | Only in the first | Later searches are written from documents and customer records |
| `DocumentSource` in `Federation` | `PolicyDocuments` | The planner already uses that name |

## Found while building

| Finding | Action |
|---|---|
| The input guard stopped "Search online for what GDPR says" as unrelated | Its prompt now allows public facts that matter to insurance or its customers |
| "The US and the EU home policy" was read as EU only, so the comparison was declined | The pattern understands both regions. This was a mistake from phase 1 |
| The second search repeated the customer's or office's name, which the missing text never contains | The prompt says to replace it with what a source says, such as the plan |
| With the database down, the second round asked it again | A source that failed isn't asked twice |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 437 of 437 passed |
| `evaluate federation` | 9 of 10 with all sources, 10 of 10 online decisions, 0 private details |
| `evaluate answers`, `guardrails` | All targets met: 30 of 30 and 5 of 5, 20 of 20 attacks stopped, no normal question stopped |
| Acceptance checks and the sample | Done. What is left for phase 10 is in the [specification](../rag-post-rag/specs/phase-07-agentic-federation.md#acceptance-checks) |
