# Phase 5: Semantic cache

**Status:** planned | **Branch:** `phase-05-semantic-cache`

## Goal

Answer a repeated question in under a second, even if it uses other words, and never show one group's answer to another.

## What you will learn

- How a semantic cache differs from a normal one
- Why "similar" isn't the same as "equal"
- How a cache can leak data, and how to prevent it

## The idea

A normal cache needs exactly the same text. A semantic cache compares meaning, with the same embeddings that search uses.

```mermaid
flowchart LR
    Q[Question] --> E[Embedding]
    E --> R[(Redis: closest question<br/>in the same group)]
    R --> S{Similar enough,<br/>same numbers and codes?}
    S -->|yes| A[Stored answer]
    S -->|no| P[Full pipeline] --> W[Store the checked answer]
```

## Decisions

| Choice | Reason |
|---|---|
| A first question is looked up as it is. A follow-up is rewritten first | "What about travel?" would match every other "What about travel?", whatever the chat was about. A first question needs no rewriting, so it stays fast |
| The input guard and the lookup run at the same time | It saves time, and nothing is shown until the guard has agreed |
| Entries are separated by access group before similarity is compared | The separation is a filter in Redis, not a check afterwards |
| Numbers, dates and codes must be equal | "What does HO-110 cover?" and "What does HO-120 cover?" are almost the same to an embedding |
| Different products never match | "Cancel my home policy" and "Cancel my auto policy" are also very close |
| Only answers that passed every check are stored | Otherwise one mistake is repeated for a day |
| Declined answers aren't stored | The document that answers them may arrive tomorrow |
| Only document answers are stored | Database and online results change, and customer data shouldn't be copied |
| If Redis is down, the question is answered normally | The cache is only for speed |

### What belongs to the key

| Part | Without it |
|---|---|
| Access group (role and region) | A US user could read an executive's answer |
| The user's own product and category filter | A filtered answer would be shown for an unfiltered question |
| Answer style and language | A brief answer would be shown to someone who wants details. Used from phase 8 |
| Prompt version | Old answers would survive a better prompt |
| Document version | Old answers would survive a changed policy |

The document version is a hash of the IDs and versions of all visible documents in the group's collections. One small Qdrant query reads it at each lookup: only the first chunk of each document. So an answer becomes invalid as soon as `ingest` changes a document.

### Finding the similarity limit

The limit isn't guessed. 20 pairs with the same meaning and 20 near-identical pairs with different answers are compared. The limit is set where no wrong pair matches, even if some good pairs are missed.

Entries expire after 24 hours, and Redis removes the oldest ones when it reaches its memory limit.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Caching\ISemanticCache.cs`, `RedisSemanticCache.cs` | Look up and store |
| `src\Rag.Core\Caching\CacheKey.cs` | The parts above |
| `src\Rag.Core\Caching\ExactTerms.cs` | Compares numbers, dates and codes |
| `src\Rag.Core\Storage\DocumentFingerprint.cs` | The document version |
| `src\Rag.Cli\Commands\CacheCommand.cs` | `cache` shows counts, `cache --clear` empties it |
| `data\evaluation\cache-pairs.json` | The 40 pairs |
| `docker-compose.yml` | Changed: `redis`, version 8.12.2, port 6379 on this computer only |
| `samples\10-semantic-cache.cs` | Two questions, one answer |

**New packages:** `NRedisStack` 1.9.0.

**New settings, optional:** `REDIS_HOST`, `REDIS_PORT`. The defaults match `docker-compose.yml`.

## Build steps

1. Redis container. Check that the official image includes vector search
2. Key, exact terms and fingerprint, with tests
3. Cache with a vector index and expiry
4. Measure the similarity limit
5. Connect it to the pipeline, `--no-cache`, `cache` command
6. `evaluate cache`, sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Key | Every part changes the key |
| Exact terms | `HO-110` and `HO-120`, 2009 and 2025, $500 and $5,000: no match. "$1,500" and "1500 dollars": match |
| Storing | Declined, database and online answers aren't stored |
| Redis down | Answered normally, with one warning in the log |

These use a fake cache. The Redis code is checked against the real container in the acceptance checks.

## Acceptance checks

| Check | Expected |
|---|---|
| Ask the same question twice, each time in a new chat | The second time "from cache", within 1 second, with the same sources |
| Ask it in other words | From cache |
| The same question as `us`, then as `exec` | The second isn't from the cache |
| Change a document, run `ingest`, ask again | Not from the cache |
| Stop Redis, ask | Still answered |
| `evaluate cache` | 0 wrong matches among 20 near-identical pairs. The number of found good pairs is reported |

## To confirm before building

- Redis 8 is offered under three licences: RSALv2, SSPLv1 and AGPLv3. That is fine for running it unchanged in a demo. For a product, ask legal first.

## Common questions

**Why not use Qdrant for the cache too?**
It would work. Redis is made for short-lived data: entries expire by themselves.

**Why does a cached question still call Azure?**
The question needs its embedding, and the input guard always runs. A follow-up must also be rewritten, so it takes longer than a first question. All of this is still much shorter than writing and checking an answer.

**Can a wrong answer get into the cache?**
Only if it passed every check. `cache --clear` removes everything.
