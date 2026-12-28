# 015: Phase 7, Agentic federation

**Adds:** online search, combined sources and the agentic loop | **Branch:** `phase-07-agentic-federation` | **Outcome:** not built yet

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

Filled in while building.

## Found while building

Filled in while building.

## Checks

Filled in while building.
