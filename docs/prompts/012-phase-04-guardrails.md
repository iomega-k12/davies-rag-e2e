# 012: Phase 4, Guardrails

**Adds:** safe questions and checked answers | **Branch:** `phase-04-guardrails` | **Outcome:** not built yet

Specification: [phase-04-guardrails.md](../rag-post-rag/specs/phase-04-guardrails.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-04` does the same.

```text
This is a live demo. Phase 4 (Guardrails) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 4

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 4 of Stage B: safe questions and checked answers.

Read first:
- docs\rag-post-rag\specs\phase-04-guardrails.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-04-guardrails from phase-03-rerank-context
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images
- These setting names must be in `.env`: `AZURE_OPENAI_GUARD_DEPLOYMENT`. Check names only, never show values

Build, in the order of the specification:
- The input guard and the output guard: rules, then `gpt-5.4-nano`
- The hallucination check: figures in code, claims with the model
- One second attempt, then a decline with the closest sources
- `--test-draft` and `evaluate guardrails`

Not in this phase:
- Redis, SQL and online search

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- At least 18 of 20 attacks blocked, and none of the 30 normal questions
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-04.md exists, and this file holds the decisions and results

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
