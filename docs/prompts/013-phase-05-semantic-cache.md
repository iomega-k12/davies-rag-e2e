# 013: Phase 5, Semantic cache

**Adds:** reusing checked answers | **Branch:** `phase-05-semantic-cache` | **Outcome:** built

Specification: [phase-05-semantic-cache.md](../rag-post-rag/specs/phase-05-semantic-cache.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-05` does the same.

```text
This is a live demo. Phase 5 (Semantic cache) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 5

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 5 of Stage B: reusing checked answers.

Read first:
- docs\rag-post-rag\specs\phase-05-semantic-cache.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-05-semantic-cache from phase-04-guardrails
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- Redis in Docker Compose
- The cache key, the comparison of numbers and codes, and the document version
- The measured similarity limit
- `--no-cache`, the `cache` command and `evaluate cache`

Not in this phase:
- Caching declined, database or online answers

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- No wrong match among 20 near-identical pairs, and no answer crosses an access group
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-05.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant, redis

## Questions and decisions

| Question | Decision |
|---|---|
| How does the cache decide that two questions mean the same? | Similarity finds candidates, code compares figures, `gpt-5.4-mini` confirms |
| Does the guard's model check exactly the same question again? | No. Only questions that passed it are stored. The rules still run |
| Which server? | Redis 8.12.2, unchanged. The licence is noted in the specification |

These details changed while building:

| Planned | Built | Reason |
|---|---|---|
| A measured similarity limit | A limit of 0.6 for candidates only, then code and a model | Wrong pairs reach 0.97, right ones only 0.68. No limit separates them |
| The input guard always runs | Its model is skipped for exactly the same first question | It takes 1 to 2 seconds, and the target is one |
| Style and language in the key | Added in phase 8 | Nothing uses them yet |
| Only the version of the answer prompt in the key | The versions of all prompts, and the model names | They all influence the answer |

## Found while building

| Finding | Action |
|---|---|
| `gpt-5.4-nano` found only 5 or 6 of 20 questions in other words | `gpt-5.4-mini` compares |
| "A rental car after an accident" matched "in an accident" in 1 of 2 runs | The model names the difference before it decides. 0 wrong matches in the 4 runs after that |
| Chunks are counted from 1, not 0. The document version would have been the same for everyone, and never changed | Corrected, and checked with a really changed document |
| A follow-up that the planner couldn't rewrite stayed "What about travel?" | The plan says whether a question is complete. Otherwise the cache isn't used |
| A question can contain a card number, and would be kept for a day | Such questions aren't stored |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 318 of 318 passed |
| `evaluate cache`, last 3 runs with the final prompt | 0 wrong matches, 20 of 20 found |
| 40 other pairs, 4 runs | 0 wrong matches, 17 to 18 of 20 found |
| `evaluate answers`, run twice | 29 and 30 of 30, all 5 without an answer declined, no restricted sources |
| `evaluate routing` | Right source 20 of 20, follow-ups 14 of 14, right chunk in the top 5 before reranking 27, target 27 |
| `evaluate guardrails` | 20 of 20 attacks stopped, 0 of 30 test questions |
| Acceptance checks and the sample | Done, see the [specification](../rag-post-rag/specs/phase-05-semantic-cache.md#acceptance-checks) |
