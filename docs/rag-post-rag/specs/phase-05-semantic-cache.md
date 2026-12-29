# Phase 5: Semantic cache

**Status:** built | **Branch:** `phase-05-semantic-cache`

## Goal

Answer a repeated question in under a second and the same question in other words in about 3 seconds, and never show one group's answer to another.

## What you will learn

- How a semantic cache differs from a normal one
- Why "similar" isn't the same as "equal"
- How a cache can leak data, and how to prevent it

## The idea

A normal cache needs exactly the same text. A semantic cache compares meaning, with the same embeddings that search uses.

```mermaid
flowchart LR
    Q[Question] --> S{Same text,<br/>same group?}
    S -->|yes| A[Stored answer]
    S -->|no| R[(Redis: closest<br/>questions of the group)]
    R --> E{Same figures,<br/>codes, products?}
    E -->|yes| M{Model: do both<br/>ask the same?}
    M -->|yes| A
    E -->|no| P[Full pipeline]
    M -->|no| P
    P --> W[Store the checked answer]
```

## Similar isn't equal

The first plan was a similarity limit: above it, two questions count as equal. Measuring showed that no such limit exists:

| Stored question | New question | Similarity | Same answer? |
|---|---|---|---|
| Is theft **from** my car covered? | Is theft **of** my car covered? | 0.97 | No |
| Which segment has the **best** combined ratio? | Which segment has the **worst** combined ratio? | 0.93 | No |
| How long can my house stand empty before you treat it as vacant? | After how many days without anyone living there is my home considered vacant? | 0.77 | Yes |
| When is my car a total loss? | At what point do you write off my car? | 0.68 | Yes |

An embedding says what a question is *about*. The first two pairs are about the same things, but ask for something else. A limit above 0.97 would be safe, but find almost nothing in other words.

So the similarity only picks candidates. Then code and a model decide:

| Step | Finds | Cost |
|---|---|---|
| 1. Exactly the same text | A repeated question | No model, 0.1 seconds |
| 2. Up to 10 closest questions, with a similarity of at least 0.6 | Candidates | One embedding |
| 3. Figures, codes, regions and products compared in code | `HO-110` or `HO-120`, 2024 or 2025, home or auto | Nothing |
| 4. `gpt-5.4-mini` compares the best 3 | "From" or "of", best or worst | One call, 1 to 2 seconds |

In step 4, the model first has to name the difference, and then decides. Without that, it once accepted "a rental car **after** an accident" for "a rental car **in** an accident".

## Decisions

| Choice | Reason |
|---|---|
| `gpt-5.4-mini` confirms a match, not `gpt-5.4-nano` | In a first test, both made no wrong match, but nano found only 5 or 6 of 20 questions in other words. Mini found 17 or 18 |
| Exactly the same first question skips the guard's model | Its text already passed the guard, or it would not be stored. The rules still run |
| Every other question is checked by the guard as before | A match in other words isn't proof that the text is harmless |
| The lookup runs at the same time as the guard and the plan | If nothing fits, almost no time is lost. If something fits, the plan is thrown away |
| A follow-up is looked up after rewriting | "What about travel?" would match every other "What about travel?", whatever the chat was about |
| A follow-up that couldn't be rewritten is neither looked up nor stored | It is only clear inside its own chat |
| Groups are separated before similarity is compared | The separation is a filter in Redis, not a check afterwards |
| Only answers that passed every check are stored | Otherwise one mistake is repeated for a day |
| Declined answers aren't stored | The document that answers them may arrive tomorrow |
| Questions with a card, account or social security number aren't stored | The question is kept in Redis for a day |
| The steps never show the stored question | A colleague may have asked it |
| Redis keeps everything in memory only | The cache is only for speed. A restart empties it, and no question stays on disk |
| If Redis is down, the question is answered normally | One line in the steps says so |

### What belongs to the key

| Part | Without it |
|---|---|
| Access group: role and region | A US user could read an executive's answer |
| The user's own product and category filter | A filtered answer would be shown for an unfiltered question |
| Versions of all prompts | Old answers would survive a better prompt |
| Names of the models | Old answers would survive a better model |
| Document version | Old answers would survive a changed policy |

Phase 8 adds the answer style and language.

The parts become one hash, the *scope*. Two questions are only compared if their scopes are equal.

The document version is a hash of all documents that the user may see. Each lookup reads it from Qdrant, from the first chunk of each document only. So an answer becomes unusable as soon as `ingest` changes a document, without deleting anything. Changing the document back makes the answer valid again.

Entries expire after 24 hours. When 100 MB are full, Redis removes the ones that expire first.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Caching\AnswerCache.cs` | Decides whether a stored answer fits. Start here |
| `src\Rag.Core\Caching\CacheKey.cs` | The parts above |
| `src\Rag.Core\Caching\ExactTerms.cs` | Compares figures, codes, regions and products |
| `src\Rag.Core\Caching\SameQuestionChecker.cs`, `SameQuestionVerdict.cs` | Asks the model |
| `src\Rag.Core\Caching\ISemanticCache.cs`, `RedisSemanticCache.cs` | Reads and writes Redis |
| `src\Rag.Core\Caching\CacheSlot.cs`, `CacheLookup.cs`, `CachedAnswer.cs` | Small records between them |
| `src\Rag.Core\Prompts\same-question.md` | The new template |
| `src\Rag.Core\Storage\IDocumentVersion.cs`, `DocumentFingerprint.cs` | The document version |
| `src\Rag.Core\Embeddings\IEmbedder.cs` | Lets tests replace Azure |
| `src\Rag.Core\Answering\AnswerPipeline.cs` | Changed: looks up before the search, stores after the checks |
| `src\Rag.Core\Routing\QueryPlan.cs`, `PlanValidator.cs` | Changed: say whether a question is complete without the chat |
| `src\Rag.Core\Evaluation\CacheEvaluator.cs`, `CacheReport.cs`, `CachePairs.cs` | `evaluate cache` |
| `src\Rag.Cli\Commands\CacheCommand.cs` | `cache` counts the answers, `cache --clear` deletes them |
| `data\evaluation\cache-pairs.json` | 20 pairs with the same meaning, 20 that only look the same |
| `docker-compose.yml` | Changed: `redis`, on this computer only |
| `samples\10-semantic-cache.cs` | One stored answer, five questions |

**New package:** `NRedisStack` 1.9.0, MIT licence. **New image:** `redis:8.12.2`, which includes vector search.

**New settings, optional:** `REDIS_HOST`, `REDIS_PORT`. The defaults match `docker-compose.yml`.

**New option:** `ask --no-cache` neither reads nor stores answers. `--no-rerank`, `--show-prompt`, `--show-ranking` and `--test-draft` do the same, because they need every step.

## Build steps

1. Redis container, with a check that it includes vector search
2. Key, exact terms and document version, with tests
3. Cache with a vector index and expiry
4. Measure similarity, then add the model that compares
5. Connect it to the pipeline, `--no-cache`, `cache` command
6. `evaluate cache`, sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Key | Every part changes the scope. The user's name doesn't |
| Exact terms | `HO-110` and `HO-120`, $500 and $5,000, $500 and €500, US and EU: no match. "$1,500" and "1500 dollars": match |
| Lookup | Same text needs no model. Other words need its consent. Another figure never reaches it |
| Access | Another group or filter never gets the answer |
| Storing | Declined answers and private questions aren't stored. A changed document makes answers unusable |
| Follow-ups | Looked up as the complete question. An unclear one is neither looked up nor stored |
| Guard | An attack is stopped, even if a stored question would fit |
| Failure | Redis or the comparing model down: answered normally |

These use a fake cache. The Redis code is checked against the real container below.

## Acceptance checks

Real results of 29 December 2026:

| Check | Result |
|---|---|
| Ask the same question again | From the cache in 0.1 seconds, 0.7 with starting the program. Same text and sources |
| Ask it in other words | From the cache in 2.5 and 2.8 seconds, instead of about 9 |
| The same question as `us`, `eu` and `exec` | Each group gets its own answer, also in other words |
| "What about travel?" in two chats | The second one from the cache, found as "How do I cancel my travel policy?" |
| Change a title, run `ingest`, ask again, in a temporary collection | Not from the cache. After changing it back: from the cache again |
| Stop Redis during a chat, and start it again | Answered without it, then stored again |
| `evaluate cache`, last 3 runs with the final prompt | 0 wrong matches, 20 of 20 in other words found |
| 40 other pairs that weren't used to write the prompt, 4 runs | 0 wrong matches, 17 to 18 of 20 found |
| `evaluate answers`, without the cache, run twice | 29 and 30 of 30. All 5 without an answer declined, both times |

A question in other words, as `ask` shows it:

```text
ask --user us "What do I get if somebody steals my wedding ring?"

  Plan          2.5 s  us_policy; also searching "theft of jewelry" and "stolen personal property"
  Guard         2.5 s  ok
  Cache         2.8 s  same meaning, answered just now

Answer
  For a stolen wedding ring, the most we pay is $1,500 for each event. ...
```

### What is still wrong

| Finding | Next step |
|---|---|
| A question in other words takes 2 to 3 seconds, not one | None planned. It needs the guard, an embedding and the comparison |
| A few pairs are missed, such as "Can my son drive my car?" and "Is my son insured when he drives my car?" | None planned. A miss only costs time, a wrong match gives a wrong answer |
| Words for regions and products are compared in English only | None planned. The model still compares the rest |
| A name inside a question is stored for up to a day. Only numbers are recognised | Decide with the data protection team before using real data |

## Decided before building

- `gpt-5.4-mini` confirms that two questions mean the same.
- Exactly the same first question skips the guard's model.
- Redis 8 is used unchanged. It is offered under three licences: RSALv2, SSPLv1 and AGPLv3. That is fine for a demo. For a product, ask legal first.

## Common questions

**Why not use Qdrant for the cache too?**
It would work. Redis is made for short-lived data: entries expire by themselves.

**Why not use a higher similarity limit and no model?**
The most similar wrong pair has 0.97. Above that, only almost identical wording is left, and the cache would hardly be semantic.

**Can a wrong answer get into the cache?**
Only if it passed every check. `cache --clear` removes everything.

**Can two people in the same group see each other's questions?**
No. They can get the same answer, but neither the steps nor the `cache` command show a question.
