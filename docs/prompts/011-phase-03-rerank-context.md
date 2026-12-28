# 011: Phase 3, Reranking and context

**Adds:** a local reranker and a context that fits | **Branch:** `phase-03-rerank-context` | **Outcome:** built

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

| Question | Decision |
|---|---|
| Which model file? | The one from the original publisher, Apache 2.0. The planned copy by Xenova states no licence |
| Where is it stored? | In Git, in `data\models\reranker` |

These details changed while building:

| Planned | Built | Reason |
|---|---|---|
| The model copies the important sentences, and code checks them | The model returns sentence numbers, and code copies them | Nothing can be reworded, so there is nothing to check |
| `evaluate` shows reranking | `evaluate ranking` does | `evaluate` still measures Stage A, to compare |
| Two packages | Three | Exact token counts need OpenAI's word list |

## Found while building

| Finding | Action |
|---|---|
| Reading title and heading too gives 29 in the top 3 instead of 27 | Both are part of the scored text |
| The first version lost the 2009 dwelling limit, which phase 2 had right. The scan has no headings and gets low scores | The best 3 chunks of the old edition are kept, not only the best one |
| In longer chats, "What about fire?" was often applied to an older question. Phase 2 had tested only chats with one question before | The previous question is shown separately, and longer chats were added to the test questions |
| Git would have changed the line endings of the word list, and the hash check would then fail in a new clone | `.gitattributes` keeps the files as they are |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 220 of 220 passed |
| Reranker compared with the publisher's example | 8.28 and -4.53, against 8.61 and -4.32 for the full model |
| `evaluate ranking`, run twice | 30 of 30 in the top 5. Target 29 |
| `evaluate answers`, run twice | 30 and 29 of 30. All 5 without an answer declined. No restricted sources |
| `evaluate routing`, run twice | Right source 20 of 20, follow-ups 14 of 14 |
| `evaluate` from Stage A | Unchanged: 27 of 30, no restricted results |
| Acceptance checks and the sample | Done, see the [specification](../rag-post-rag/specs/phase-03-rerank-context.md#acceptance-checks) |
| The container of Stage A with the new packages | Not built again in this phase |
