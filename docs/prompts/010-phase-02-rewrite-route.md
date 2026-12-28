# 010: Phase 2, Query rewriting and routing

**Adds:** follow-up questions and choosing where to search | **Branch:** `phase-02-rewrite-route` | **Outcome:** built

Specification: [phase-02-rewrite-route.md](../rag-post-rag/specs/phase-02-rewrite-route.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-02` does the same.

```text
This is a live demo. Phase 2 (Query rewriting and routing) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 2

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 2 of Stage B: follow-up questions and choosing where to search.

Read first:
- docs\rag-post-rag\specs\phase-02-rewrite-route.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-02-rewrite-route from phase-01-grounded-answer
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- The planner: rewriting, search versions, sources and filters in one call
- The source list made by code from the user's access, and the check of every plan
- Chat in the command line
- `evaluate routing`

Not in this phase:
- The database and online search. The plan's shape must allow them later

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- No forbidden source is ever searched, and search quality isn't below 27 of 30
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-02.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant

## Questions and decisions

The specification had no open points, so no questions were asked. These details changed while building:

| Planned | Built | Reason |
|---|---|---|
| The original question is always searched too | A follow-up is searched only in its complete form | "What about travel?" by itself finds random parts of the travel policy |
| The plan has a category filter | It has only sources | A source is a category, so the two were the same |
| Names are checked after rewriting | Codes, amounts and years are. For names, there is only an instruction | Code can't tell reliably what a name is |

## Found while building

| Finding | Action |
|---|---|
| 3 of 30 replies contained the description of the JSON fields instead of a plan | Azure enforces the fields with strict mode. This also covers the answers of phase 1 |
| "And the year before?" rightly became 2024, but the check rejected it as invented | A year next to a known one is allowed |
| The evaluation looked good, but "What about travel?" failed in a real chat. Real answers are longer than those in the test questions | The model first says whether the question needs the chat. Then 35 of 35 tries with real answers were right |
| The added searches pushed the 2009 edition out of the sources for one question, in 5 of 5 tries | The user's own words count double. Now it is missing in 2 of 5 |
| Phase 1 once gave the price of another endorsement for HO-93 | Noted as a test for phase 4 |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 203 of 203 passed |
| `evaluate routing`, run twice | Right source 20 of 20, only the right one 17 of 20, follow-ups 10 of 10 |
| Planned search, run twice | 28 and 29 of 30 in the top 5. Target 27 |
| `evaluate answers`, run twice | 30 of 30, and all 5 without an answer declined |
| Forbidden sources | 0 chosen and 0 found, also when the question asked for them |
| `evaluate` from Stage A | Unchanged: 27 of 30, no restricted results |
| Acceptance checks and both samples | Done, see the [specification](../rag-post-rag/specs/phase-02-rewrite-route.md#acceptance-checks) |
