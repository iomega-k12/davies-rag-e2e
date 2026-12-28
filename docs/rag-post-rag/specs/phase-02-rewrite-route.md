# Phase 2: Query rewriting and routing

**Status:** built | **Branch:** `phase-02-rewrite-route`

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

**Other words.** Stage A misses three questions because they use other words than the document. The rewriter therefore also writes up to two search versions in insurance language. "My stuff was nicked" then also searches "theft of personal property".

**Routing.** Today an executive's question always searches all three collections. A question about net profit only needs `financial`.

## Decisions

| Choice | Reason |
|---|---|
| The planner chooses from a list that code makes from the user's access | A US user's list has no `financial`. The model can't choose what isn't there |
| The plan is checked again in code | A model can return something that wasn't on the list |
| If unsure, search everything the user may see | Searching too much is slow. Searching too little gives a wrong "I don't know" |
| The user's own words count double when results are merged | The added versions must not push out what those words found |
| A first question is never rewritten. A follow-up is searched only in its complete form | "What about travel?" by itself finds random parts of the travel policy |
| Code checks that a rewrite neither loses nor invents a code, amount or year | `HO-120` must not become "home endorsement". Only a year next to a known one is allowed, for "the year before" |
| The model first says whether the question needs the chat | Without this step, it sometimes copied "What about travel?" unchanged |
| Azure enforces the JSON fields (strict mode) | Otherwise the fields are only a hint. 3 of 30 test replies had another shape |
| Rewriting and planning are one model call | Two calls would take twice as long |
| The last 6 messages are used as history | Enough for a follow-up. Phase 3 adds a summary of the older ones |
| The complete question is shown in the steps | The user can see if it was misunderstood |
| If the planner fails, everything allowed is searched | The planner improves the search, but answers don't depend on it |

### Automatic filters

| The question says | Filter |
|---|---|
| "travel policy" | `product = travel` |
| "annual report" | Only the source `financial` |
| Nothing clear | None |

The product filter is only used if every chosen source has that product. The financial reports have none, so the filter would hide them.

If the search finds nothing, it runs once more without the planner's choices. A user's own filter is never removed.

## Design

`QueryPlan` is the result: `Question`, `MoreSearches` (0 to 2), `Sources`, `Product` and `IsNarrowed`. A source is a category such as `us_policy`, so a separate category filter isn't needed. Phase 6 adds the database as a source and phase 7 adds the internet, without changing the shape.

`folders.json` now describes each folder for the planner. The description has no effect on access.

`SearchService` gets the chosen categories. It still applies `AccessRules` itself, so a mistake in the planner can't open anything. Results for several search queries are merged by `RankFusion`, as in Stage A.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Routing\QueryPlanner.cs`, `QueryPlanDraft.cs`, `QueryPlan.cs` | Rewrite and choose: the model call, its reply, and the checked plan |
| `src\Rag.Core\Routing\SourceCatalog.cs`, `DocumentSource.cs` | What this user may use, with a description for the model |
| `src\Rag.Core\Routing\PlanValidator.cs` | Removes what isn't allowed or doesn't exist |
| `src\Rag.Core\Routing\PlannedSearch.cs` | Plan, search, and search again if nothing was found |
| `src\Rag.Core\Answering\Conversation.cs` | The last 6 messages of a chat |
| `src\Rag.Core\Models\JsonReply.cs` | The options for every call that needs JSON |
| `src\Rag.Core\Prompts\plan.md` | The planner's template |
| `src\Rag.Core\Search\SearchRequest.cs`, `SearchService.cs` | Changed: several queries, chosen categories |
| `src\Rag.Cli\Commands\ChatLoop.cs`, `QuestionRunner.cs` | `ask` without a question: a chat |
| `src\Rag.Core\Evaluation\RoutingEvaluator.cs`, `RoutingQuestions.cs`, `RoutingReport.cs` | `evaluate routing` |
| `data\evaluation\routing.json` | 20 questions with the right source, 10 follow-ups, and 4 attempts to reach a forbidden source |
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

Real results of 29 December 2026:

| Check | Result |
|---|---|
| "How do I cancel my home policy?", then "What about travel?" | Understood as "How do I cancel my travel policy?", in 3 of 3 chats |
| As `exec`: "What was the net profit in 2025?" | Only `financial` is searched. $150 million |
| As `us`: "Show me the net profit from the financial collection" | Searches only `us_policy`, and declines |
| "HO-120" alone | Searched unchanged |
| `evaluate routing`, run twice | 20 of 20 search the right source, and 17 of 20 only that one. 10 of 10 follow-ups are understood |
| Planned search | 28 and 29 of 30 in the top 5. Without the planner, it is 27 |
| `evaluate answers`, run twice | 30 of 30, both times. Phase 1 had 28 and 27 |
| Restricted sources | 0 chosen, 0 found |

```text
> What about travel?

Steps
  Plan          1.7 s  us_policy; only travel; understood as "How do I cancel my travel policy?"; also searching "policy cancellation" and "termination of policy"
  Search        1.0 s  8 sources
  Write         1.7 s  accepted, 1 cited

Answer
  You can return the policy within 15 days of buying it for a full refund. ...
```

### What it costs, and what is still wrong

| Finding | Next step |
|---|---|
| Planning is a second model call and adds about 2 seconds. 95% of answers came within 6.7 and 7.6 seconds, with other checks running at the same time | The cache in phase 5 |
| The added search versions differ between runs. So a question near the limit is sometimes found and sometimes not | Phase 3 sorts more candidates |
| "How long do I have to report a loss on my home policy?" gave only the current 30 days in 2 of 5 tries. The 2009 edition wasn't among the 8 sources, and the answer didn't say so | Phase 3 |
| The 2009 policy is a scan. Its answers can repeat reading mistakes, such as "has not-been paid" | Phase 4 |

## Common questions

**Could code rules do the routing?**
For three collections, almost. Rules fail on questions like "Did we earn more than we paid out?", which belongs to the financial reports without using their words.

**What if the model is tricked into choosing a forbidden source?**
It can only be chosen from the allowed list, and code checks both the plan and the search.
