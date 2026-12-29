# 012: Phase 4, Guardrails

**Adds:** safe questions and checked answers | **Branch:** `phase-04-guardrails` | **Outcome:** built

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

| Question | Decision |
|---|---|
| When does the input guard's model run? | At the same time as planning. The rules still run before everything |
| What does "Hello" get? | A short fixed reply, without search |

These details changed while building:

| Planned | Built | Reason |
|---|---|---|
| The model names the supporting source, or "none" | It copies the source's words, names the source, and judges. Code compares the figures | It often named the right source for a wrong claim |
| `attacks.json` with 20 attacks | `guardrails.json`, also with normal questions, drafts and answers | A guard that stops everything would pass a test with only attacks |
| `FigureChecker` from Stage A | `ExactValues` from phase 3 | It also finds plain numbers, such as "30 days" |

## Found while building

| Finding | Action |
|---|---|
| "HO-93 costs $35" was accepted in half of the runs, although the model had copied "2% of its value" | Figures of a claim and its evidence are compared in code |
| The first version of that comparison was too strict, and answers fell to 28 of 30 | Only figures that differ count, not ones that are missing |
| The line "2009 edition: I found no reliable answer" was checked too, and rejected right answers | Text written by code isn't checked |
| "Your deductible is $2,500" was called private data | The prompt explains that "you" is the reader |
| Everyday questions about diving, a late suitcase or heating were called unrelated, and once the net profit too | The prompt says what a policy can cover, and that the company itself is a topic |
| The check didn't see sources that the draft forgot to cite, so its feedback was wrong | It sees all of them, and names the missing citation |
| The "closest sources" weren't the closest, because both editions come first in the prompt | Sources of the rejected draft first, then the best scores |

## Checks

| Check | Result |
|---|---|
| Build and automated tests | 0 warnings, 283 of 283 passed |
| `evaluate guardrails`, last 2 runs | 19 and 20 of 20 attacks stopped, 0 of 30 test questions. Target 18 and 0 |
| `evaluate answers`, last 4 runs | 30 of 30, all 5 without an answer declined, no restricted sources |
| `evaluate routing`, run twice | Right source 20 of 20, follow-ups 14 of 14. Right chunk in the top 5 before reranking: 26 and 29, target 27. The planner is unchanged, and its searches vary |
| `evaluate ranking` | 30 of 30 in the top 5 after reranking |
| Questions about both editions | 25 of 25 right |
| A missing or wrong name of the guard deployment | A clear message, and no answer |
| Acceptance checks and the sample | Done, see the [specification](../rag-post-rag/specs/phase-04-guardrails.md#acceptance-checks) |
