# 011: Phase 3, Reranking and context

**Adds:** a local reranker and a context that fits | **Branch:** `phase-03-rerank-context` | **Outcome:** not built yet

Specification: [phase-03-rerank-context.md](../rag-post-rag/specs/phase-03-rerank-context.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-03` does the same.

```text
This is a live demo. Phase 3 (Reranking and context) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 3

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 3 of Stage B: a local reranker and a context that fits.

Read first:
- docs\rag-post-rag\specs\phase-03-rerank-context.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-03-rerank-context from phase-02-rewrite-route
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- The cross-encoder with ONNX Runtime, with a checked model file
- The context builder, the compressor and the chat summary
- `--no-rerank`, with the order before and after

Not in this phase:
- Calls to a model for reranking

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- At least 29 of 30 right chunks in the top 5. If reranking doesn't help, stop and tell me before continuing
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-03.md exists, and this file holds the decisions and results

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
