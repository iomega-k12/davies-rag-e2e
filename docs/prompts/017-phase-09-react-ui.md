# 017: Phase 9, React UI

**Adds:** the assistant in a browser | **Branch:** `phase-09-react-ui` | **Outcome:** not built yet

Specification: [phase-09-react-ui.md](../rag-post-rag/specs/phase-09-react-ui.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-09` does the same.

```text
This is a live demo. Phase 9 (React UI) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 9

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 9 of Stage B: the assistant in a browser.

Read first:
- docs\rag-post-rag\specs\phase-09-react-ui.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-09-react-ui from phase-08-rest-api
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- All mockup screens in `src\ui` with React, Vite and JavaScript
- Steps, sources, online labels and "From cache"
- Customer, claim and weather cards
- Light and dark, three screen sizes, keyboard and screen reader
- The container image with nginx

Not in this phase:
- TypeScript and component libraries
- Loading anything from other websites

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- The same layout as the mockups at 1440, 768 and 390 pixels, plus the listed additions
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-09.md exists, and this file holds the decisions and results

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
