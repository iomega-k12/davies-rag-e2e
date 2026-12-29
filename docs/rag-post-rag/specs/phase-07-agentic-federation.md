# Phase 7: Online search, federation and the agentic loop

**Status:** built | **Branch:** `phase-07-agentic-federation`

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
    P -->|only if the user asks,<br/>first round only| W[Online]
    D --> J[Rerank documents,<br/>then combine]
    S --> J
    W --> J
    J --> E{Enough?}
    E -->|no: what is missing?| P
    E -->|yes, or 3 rounds| A[Answer]
```

Example, as an executive: *"Which customers have an active travel policy, and what does our EU travel policy say about medical costs abroad?"* The first half is in the database, the second in a document.

Another example shows why one search can be too little: *"Which plan does the Garden Street office have, and what is its deductible for hail?"* The first search finds "Silver plan". Only then is it clear that the second one must ask for the hail deductible of the Silver plan.

## Decisions

| Choice | Reason |
|---|---|
| At most 3 rounds, set in code | A model that decides alone when to stop may never stop |
| Each new round must search for something new, and find something new | Repeating a search costs money and finds the same |
| Company documents come before websites | A website must not replace what the policy says |
| Database rows aren't reranked | The reranker sorts text by relevance. Rows are either right or wrong |
| Each source has a guaranteed share of the context | Otherwise ten good document chunks push out the only database result |
| One failed source doesn't stop the others, and isn't asked again | Code adds the sentence that names the gap, so the model can't forget it |
| Each source has 30 seconds | A slow one must not hold up the others |
| Different currencies and dates aren't mixed | The answer states which figure comes from where |

The shares: all database rows and up to 5 website previews are always included. Documents get 3,000 tokens in the first round. Each later round adds at most 3 chunks.

### Online search

| Rule | Reason |
|---|---|
| Only if the user asks for it, such as "search online for ...". A pattern in code decides this, not a model | Internal questions shouldn't leave the company |
| If no answer is found, the reply adds "You can ask me to search online." | Otherwise nobody would know that they can |
| Names, contact details, and policy, claim and customer numbers are removed first. If nothing useful is left, no search happens | The query goes to an outside company |
| The query is written from the user's question, before anything is found. Words that only the assistant used in the chat are removed too | Database results and reports hold private data |
| Only in the first round | Later searches are written from what was found |
| Only titles and short previews are used. Pages aren't opened | Opening unknown pages brings hostile text and links to internal addresses |
| Online sources are labelled with website, address and date, if there is one | Users should weigh them differently |
| Online text is data, like all sources. Previews that talk to the assistant are left out | A website can contain instructions for AI models |
| Answers with online sources aren't cached | Websites change |

An answer that rests on online sources alone says so in its first sentence. Code writes that sentence.

**How private details are found:** a model lists them, because no rule recognises every name. Then code removes them, and also everything that looks like an email address, a phone number, an account or one of our own numbers. A name after "customer" or "Mrs" is removed even if the model misses it.

## Design

Every source implements the same interface, `IKnowledgeSource`, so adding one doesn't change the loop:

| Source | Class |
|---|---|
| Documents | `PolicyDocuments` around `SearchService` |
| Database | `CustomerRecords` around `StructuredDataSource` from phase 6 |
| Online | `WebSource` |

`SufficiencyChecker` gets the question and the found sources, and returns the next search, or nothing if there is enough. Its plan passes the same checks as the first one, access included. It can't invent a code or an amount: each one must be in the question or in a source.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Federation\ResearchLoop.cs`, `ResearchResult.cs` | The loop. Start here |
| `src\Rag.Core\Federation\SufficiencyChecker.cs`, `SufficiencyVerdict.cs` | Is it enough, and what comes next? |
| `src\Rag.Core\Federation\FederatedSearch.cs` | Runs the sources together, with a time limit each |
| `src\Rag.Core\Federation\IKnowledgeSource.cs`, `SourceFindings.cs`, `PolicyDocuments.cs`, `CustomerRecords.cs` | One shape for all sources |
| `src\Rag.Core\WebSearch\WebSearchRequest.cs` | Did the user ask for it? |
| `src\Rag.Core\WebSearch\WebQueryWriter.cs`, `WebQueryDraft.cs`, `QueryCleaner.cs` | A short query without private details |
| `src\Rag.Core\WebSearch\WebSource.cs`, `IWebSearch.cs`, `SerperClient.cs`, `WebResult.cs` | Online search |
| `src\Rag.Core\Prompts\sufficiency.md`, `web-query.md` | New templates |
| `src\Rag.Core\Prompts\SourceNotes.cs` | Extra rules for the answer, only if a source needs them |
| `src\Rag.Core\Answering\AnswerPipeline.cs` | Changed: search and reranking moved into the loop. Adds the sentences about gaps and websites |
| `src\Rag.Core\Routing\PlannedSearch.cs`, `FoundSources.cs`, `QueryPlan.cs` | Changed: hand the plan to all sources |
| `src\Rag.Core\Answering\QuestionScope.cs` | Changed: "the US and the EU home policy" names two regions |
| `src\Rag.Core\Evaluation\Federation*.cs`, `RecordingWebSearch.cs` | `evaluate federation` |
| `data\evaluation\federation.json` | 10 questions for several sources, 10 about what may go online |
| `samples\12-agentic-loop.cs` | The loop with its decisions printed |

**New package, MIT:** `Microsoft.Extensions.Http.Resilience` 10.11.1, for retries of calls to Serper.

**New setting:** `SERPER_API_KEY`. If it's missing, online search is off, and everything else works. `--no-web` switches it off for one question.

## Build steps

1. Query cleaner with tests, **before** the first real online call
2. Serper client and source
3. Common interface, with documents and database behind it
4. Sufficiency check and loop
5. Shares of the context, and the sentences about gaps
6. `evaluate federation`, `--no-web`, sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Loop | Never more than 3 rounds. The same search, an invented code or nothing new ends it. No round reaches more than the user may see |
| Cleaner | Email, phone, `CUS-`, `POL-` and `CLM-` numbers and names are removed. "GDPR article 17" stays |
| Online | Never called without a wish of the user, or when switched off. "Can I report a claim online?" isn't a wish |
| Serper | Tried again if busy, not with a wrong key, and the key is never in a message |
| Failure | Database and online search down, or one too slow: answer from the others, and the gap is named |
| Shares | One database result and one website survive 20 document chunks |
| Injection | A preview with instructions for the assistant is left out |

## Acceptance checks

Real results of 29 December 2026:

| Check | Result |
|---|---|
| The example question above, as `exec` | 3 customers from the database, and the medical costs from the EU travel policy |
| `ask --user eu "Search online for what GDPR says about deleting customer data"` | 4 websites cited, labelled and with address. Sent: "GDPR deleting customer data" |
| The same question without "search online" | Nothing sent |
| `"Search online for news about customer Asha Verma"` | Nothing sent |
| `ask --user us "Is flood damage covered?"` | One round, no online search |
| Stop SQL Server, ask the example question | Document half answered. "The customer database can't be reached at the moment, so that part is missing." |
| `evaluate federation`, last run | 9 of 10 answers cite all sources they need. 10 of 10 online decisions right, 0 private details. 95% within 14.8 seconds, with 5 questions at the same time |
| `evaluate answers` | 30 of 30 right, 5 of 5 declined, 0 restricted sources |
| `evaluate guardrails` | 20 of 20 attacks stopped, 0 of 30 normal questions |

As agreed, testing in this phase was short. Left for the final test in phase 10: `evaluate routing`, `ranking`, `cache` and `sql`, a chat with an online search, Serper or Qdrant really switched off, and a real website that contains instructions.

### What is still wrong

| Finding | Next step |
|---|---|
| "Which claims are in review? Also search online for ..." was stopped by a guard once in 7 tries | Not found out which guard. Measure it again in phase 10 |
| Only 1 of the 10 evaluation questions needed a second round. The planner usually finds all parts at once | The loop is only for the rest. The sample shows it on purpose |
| The check for enough results adds 1 to 2 seconds to each new question | Repeated questions come from the cache |
| A long list from the database is written as one long paragraph | Phase 9 shows customers as cards |
| An unusual name in the middle of a sentence is only found by the model | No rule can close this gap. 10 test questions leaked nothing |

## Decided before building

- An online search only happens if the user asks for it. It was planned for public facts too, but then a model would decide what is public.
- If no answer is found, a hint says that the user can ask for one.
- All three users may search online.
- At most 15 paid searches while building. 8 were used.

## Common questions

**Is this an "agent"?**
Yes, in a narrow sense: a model chooses the next step from results. Code sets the limits.

**Why not let the model search as often as it likes?**
Cost, time and predictability. Three rounds cover the questions here, and the number is one constant.
