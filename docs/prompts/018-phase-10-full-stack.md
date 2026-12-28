# 018: Phase 10, Full stack

**Adds:** everything with one command, and the final measurements | **Branch:** `phase-10-full-stack` | **Outcome:** not built yet

Specification: [phase-10-full-stack.md](../rag-post-rag/specs/phase-10-full-stack.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-10` does the same.

```text
This is a live demo. Phase 10 (Full stack) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 10

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 10 of Stage B: everything with one command, and the final measurements.

Read first:
- docs\rag-post-rag\specs\phase-10-full-stack.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-10-full-stack from phase-09-react-ui
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- Ready checks, start order and one-time jobs in Docker Compose
- The setup and smoke test scripts
- `evaluate all`, run twice, with recorded results
- All root documents
- A rehearsal of every phase switch

Not in this phase:
- New features

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- A new clone works with only Docker and `.env`, and every target is reported as met or missed
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-10.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant, redis, sqlserver, api, ui

## Questions and decisions

Filled in while building.

## Found while building

Filled in while building.

## Checks

Filled in while building.
