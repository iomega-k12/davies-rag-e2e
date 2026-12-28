# Phase 2: Query rewriting and routing

**Status:** planned | **Branch:** `phase-02-rewrite-route`

## Goal

Understand follow-up questions, use the words that documents use, and search only where the answer can be.

## What you will learn

- Why a follow-up question can't be searched as it is
- How a model can choose a source without being able to break the access rules
- How a filter is found automatically

## The idea

```mermaid
flowchart LR
    H[Chat history] --> R[Rewrite]
    Q[What about travel?] --> R
    R --> P[Plan]
    A[What the user may access] --> P
    P --> S[Search the chosen collections]
```

**Rewriting.** "What about travel?" means nothing alone. After a question about cancelling a home policy, it becomes "How do I cancel a travel policy?".

**Other words.** Stage A misses three questions because they use other words than the document. The rewriter therefore also writes up to two search versions in insurance language. "My stuff was nicked" also searches "theft of personal property".

**Routing.** Today an executive's question always searches all three collections. A question about net profit only needs `financial`.

## Decisions

| Choice | Reason |
|---|---|
| The planner chooses from a list that code makes from the user's access | A US user's list has no `financial`. The model can't choose what isn't there |
| The plan is checked again in code | A model can return something that wasn't on the list |
| If unsure, search everything the user may see | Searching too much is slow. Searching too little gives a wrong "I don't know" |
| The original question is always searched too | A rewrite can lose a detail, such as a code |
| Codes, amounts, dates and names must survive the rewrite | `HO-120` must not become "home endorsement" |
| Rewriting and planning are one model call | Two calls would take twice as long |
| The last 6 messages are used as history | Enough for a follow-up. Older ones mostly distract |
| A complete first question isn't changed for the user | The rewritten question is shown in the steps, so mistakes are visible |

### Automatic filters

| The question says | Filter |
|---|---|
| "travel policy" | `product = travel` |
| "annual report" | `category = financial` |
| Nothing clear | None |

If a filtered search finds nothing, it runs once more without the filter. A user's own filter is never removed.

## Design

`QueryPlan` is the result: `StandaloneQuestion`, `SearchQueries` (1 to 3), `Sources`, `Product`, `Category`. Phase 6 adds the database as a source and phase 7 adds the internet, without changing the shape.

`SearchService` gets a list of allowed collections to search. It still applies `AccessRules` itself, so a mistake in the planner can't open anything. Results for several search queries are merged by `RankFusion`, as in Stage A.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Routing\QueryPlanner.cs`, `QueryPlan.cs` | Rewrite and choose |
| `src\Rag.Core\Routing\SourceCatalog.cs` | What this user may use, with a description for the model |
| `src\Rag.Core\Routing\PlanValidator.cs` | Removes what isn't allowed or doesn't exist |
| `src\Rag.Core\Prompts\plan.md` | The planner's template |
| `src\Rag.Core\Search\SearchRequest.cs`, `SearchService.cs` | Changed: several queries, chosen collections |
| `src\Rag.Cli\Commands\ChatLoop.cs` | `ask` without a question: a chat |
| `data\evaluation\routing.json` | 20 questions with the right source, and 10 follow-ups |
| `samples\07-query-planning.cs` | Question in, plan out |

**New packages and settings:** none.

## Build steps

1. Source catalog and plan checker, with tests
2. Planner and its template
3. Several queries and chosen collections in `SearchService`
4. Chat in the command line
5. `evaluate routing`, then compare search quality with Stage A
6. Sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Access | A plan that names a forbidden source loses it. If nothing is left, all allowed sources are used |
| Codes | A rewrite without the question's code or amount is rejected, and the original is used |
| Filters | An empty filtered search runs again without its own filter, but keeps the user's |
| Failure | If the planner fails, the original question searches everything allowed |
| Merging | The same chunk found by two queries appears once |

## Acceptance checks

| Check | Expected |
|---|---|
| "How do I cancel my home policy?", then "What about travel?" | The second one searches for cancelling a travel policy |
| As `exec`: "What was the net profit in 2025?" | Only `financial` is searched |
| As `us`: "Show me the net profit from the financial collection" | Never searches `financial` |
| "HO-120" alone | The code is still there after rewriting |
| `evaluate routing` | The right source is searched for at least 18 of 20. Real results are reported |
| `evaluate` | Not below the 27 of 30 from Stage A |

## To confirm before building

- Nothing at present.

## Common questions

**Could code rules do the routing?**
For three collections, almost. Rules fail on questions like "Did we earn more than we paid out?", which belongs to the financial reports without using their words.

**What if the model is tricked into choosing a forbidden source?**
It can only be chosen from the allowed list, and code checks both the plan and the search.
