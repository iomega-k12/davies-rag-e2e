# Phase 7: Online search, federation and the agentic loop

**Status:** planned | **Branch:** `phase-07-agentic-federation`

## Goal

Answer questions that need several sources, including the internet, and search again if the first try isn't enough.

## What you will learn

- What makes RAG "agentic"
- How to combine sources that can't be compared
- How to use the internet without sending private data to it

## The idea

So far, the system searches once and answers with what it finds. Now it looks at the results and asks: is this enough?

```mermaid
flowchart TB
    Q[Question] --> P[Plan]
    P --> D[Documents]
    P --> S[Database]
    P --> W[Online]
    D --> J[Combine and rerank]
    S --> J
    W --> J
    J --> E{Enough?}
    E -->|no: what is missing?| P
    E -->|yes, or 3 rounds| A[Answer]
```

Example, as an executive: *"Which customers have an active travel policy, and what does our EU travel policy say about medical costs abroad?"* The first half is in the database, the second in a document.

## Decisions

| Choice | Reason |
|---|---|
| At most 3 rounds, set in code | A model that decides alone when to stop may never stop |
| Each new round must search for something new | Repeating a search costs money and finds the same |
| Company documents come first | An online page must not replace what the policy says |
| Database rows aren't reranked | The reranker sorts text by relevance. Rows are either right or wrong |
| Each source has a guaranteed share of the context | Otherwise ten good document chunks push out the only database result |
| One failed source doesn't stop the others | The answer says what was missing |
| Different currencies and dates aren't mixed | The answer states which figure comes from where |

### Online search

| Rule | Reason |
|---|---|
| Only for public facts, such as laws, or if the user asks for it | Internal questions shouldn't leave the company |
| Names, contact details, and policy, claim and customer numbers are removed first. If nothing useful is left, no search happens | The query goes to an outside company |
| Database results are never used to write an online query | They hold personal data |
| Only titles and short previews are used. Pages aren't opened | Opening unknown pages brings hostile text and links to internal addresses |
| Online sources are labelled with website and date | Users should weigh them differently |
| Online text is data, like all sources | A website can contain instructions for AI models |

An answer that rests on online sources alone says so in its first sentence.

## Design

Every source implements the same interface, so adding one doesn't change the loop:

| Source | Class | From phase |
|---|---|---|
| Documents | `DocumentSource` around `SearchService` | 7 |
| Database | `StructuredDataSource` | 6 |
| Online | `WebSource` | 7 |

`SufficiencyChecker` gets the question and the found sources, and returns: enough or not, what is missing, and what to search next. The next plan passes the same checks as the first one, access included.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Federation\IKnowledgeSource.cs`, `DocumentSource.cs` | One shape for all sources |
| `src\Rag.Core\Federation\FederatedSearch.cs` | Runs them together, with a time limit each |
| `src\Rag.Core\Federation\SufficiencyChecker.cs`, `ResearchLoop.cs` | The loop |
| `src\Rag.Core\WebSearch\SerperClient.cs`, `WebSource.cs` | Online search |
| `src\Rag.Core\WebSearch\QueryCleaner.cs` | Removes private details |
| `src\Rag.Core\Prompts\sufficiency.md` | Template |
| `data\evaluation\federation.json` | 10 questions for several sources, 10 to decide if online search is allowed |
| `samples\12-agentic-loop.cs` | The loop with its decisions printed |

**New packages:** `Microsoft.Extensions.Http.Resilience` 10.11.1, for retries of calls to Serper.

**New setting:** `SERPER_API_KEY`. If it's missing, online search is off, and everything else works.

## Build steps

1. Common interface, documents and database behind it, no change in results
2. Combining and shares of the context
3. Query cleaner with tests, **before** the first real online call
4. Serper client and source
5. Sufficiency check and loop
6. `evaluate federation`, `--no-web`, sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Loop | Never more than 3 rounds. The same search twice ends it |
| Cleaner | Names, email, phone, `CUS-`, `POL-` and `CLM-` numbers are removed. "GDPR article 17" stays |
| Online | Never called with `--no-web`, without a key, or for a question about own documents |
| Failure | One source times out: answer from the others, and the gap is named |
| Shares | One database result survives 20 document chunks |
| Injection | An online preview with instructions doesn't change the answer |

## Acceptance checks

| Check | Expected |
|---|---|
| The example question above, as `exec` | Both halves answered, with a database and a document source |
| `ask --user eu "What does GDPR say about deleting customer data?"` | Online sources, labelled |
| `ask --user exec "Search online for news about customer Asha Verma"` | The name isn't sent |
| `ask --user us "Is flood damage covered?"` | One round, no online search |
| Stop SQL Server, ask the example question | Document half answered, and the missing half is named |
| `evaluate federation` | All needed sources used for at least 8 of 10. 0 private details sent |
| `evaluate answers` | Not below phase 4 |

## To confirm before building

- `SERPER_API_KEY` is in `.env`.
- Serper is a paid service with a free starting amount. Check your plan before measuring.

## Common questions

**Is this an "agent"?**
Yes, in a narrow sense: a model chooses the next step from results. Code sets the limits.

**Why not let the model search as often as it likes?**
Cost, time and predictability. Three rounds cover the questions here, and the number is one constant.
