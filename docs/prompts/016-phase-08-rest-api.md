# 016: Phase 8, REST API

**Adds:** the assistant as a REST API with an agent | **Branch:** `phase-08-rest-api` | **Outcome:** not built yet

Specification: [phase-08-rest-api.md](../rag-post-rag/specs/phase-08-rest-api.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-08` does the same.

```text
This is a live demo. Phase 8 (REST API) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 8

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 8 of Stage B: the assistant as a REST API with an agent.

Read first:
- docs\rag-post-rag\specs\phase-08-rest-api.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-08-rest-api from phase-07-agentic-federation
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images
- The database setup script creates `SQL_APP_PASSWORD` in `.env`. Never show the values

Build, in the order of the specification:
- The API project in `src\api` with Microsoft Agent Framework
- JSON and streaming endpoints on the same `ChatService`
- Users, preferences and chats in SQL Server
- Weather, time and preference tools
- Health, readiness and OpenAPI
- The container image

Not in this phase:
- A second implementation of any RAG step. The API uses `Rag.Core`

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- No answer text before the check, chats survive a restart, and no user can read another's chat
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-08.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant, redis, sqlserver, api

## Questions and decisions

Filled in while building.

## Found while building

Filled in while building.

## Checks

Filled in while building.
