# 010: Phase 2, Query rewriting and routing

**Adds:** follow-up questions and choosing where to search | **Branch:** `phase-02-rewrite-route` | **Outcome:** not built yet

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

Filled in while building.

## Found while building

Filled in while building.

## Checks

Filled in while building.
