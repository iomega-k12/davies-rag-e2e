# 009: Phase 1, Grounded answers

**Adds:** written answers with sources, or an honest decline | **Branch:** `phase-01-grounded-answer` | **Outcome:** not built yet

Specification: [phase-01-grounded-answer.md](../rag-post-rag/specs/phase-01-grounded-answer.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-01` does the same.

```text
This is a live demo. Phase 1 (Grounded answers) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 1

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 1 of Stage B: written answers with sources, or an honest decline.

Read first:
- docs\rag-post-rag\specs\phase-01-grounded-answer.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-01-grounded-answer from master
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- The model client with retries and time limits
- The prompt template, and the pipeline with `PrepareAsync` and `CheckAsync`
- The `ask` command with `--show-prompt`
- `evaluate answers`

Not in this phase:
- Rewriting, reranking, guardrails and the cache

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- At least 27 of 30 answers right, and all 5 questions without an answer declined
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-01.md exists, and this file holds the decisions and results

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
