# 009: Phase 1, Grounded answers

**Adds:** written answers with sources, or an honest decline | **Branch:** `phase-01-grounded-answer` | **Outcome:** built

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

| Question | Decision |
|---|---|
| May the model ask which edition is meant? | No. If the question names none, it answers for both editions |

## Found while building

| Finding | Action |
|---|---|
| With 5 sources, 26 to 27 of 30 answers were right. With 8, it was 28 | 8 sources |
| The model gave current values for the 2009 edition ("also $1,500", when it was $1,000). Instructions didn't stop it | The old edition has its own field, and code checks its numbers |
| A first check read the finished sentences. It declined good answers, and the result fell to 25 of 30 | Replaced by the separate field |
| An EU user who asked about the US policy sometimes got EU values. The prompt didn't show the region of a source | The region is in the prompt, and code leaves out the other region |
| The first version of that rule also removed the financial reports | They cover all regions, so they stay |
| Any question with "2009" dropped the current policy, such as "My roof was built in 2009" | Only "2009 edition", "2009 policy" and similar words count |
| Many evaluations at the same time reached Azure's request limit | `evaluate answers` asks 4 questions at a time |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 179 of 179 passed |
| `evaluate answers`, run twice | 28 and 27 of 30. All 5 without an answer declined. 0 restricted sources among 233 in each run |
| Time | 95% of answers within 2.6 and 2.4 seconds, with 4 at the same time |
| 5 questions about both editions, 5 times each | No wrong 2009 value. 3 were right each time, and 2 said that no reliable 2009 answer was found |
| EU user asks about the US policy | Declined 5 of 5 times |
| `evaluate` from Stage A | Unchanged: 27 of 30, no restricted results |
| Acceptance checks and the sample | Done, see the [specification](../rag-post-rag/specs/phase-01-grounded-answer.md#acceptance-checks) |

The misses are listed in the specification.
