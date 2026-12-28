# Slice 2: Keyword and hybrid search

**Status:** built

## Goal

Search by meaning, by words, or by both, and compare the results side by side.

## What you will learn

- When semantic search struggles, and why keyword search helps
- How BM25 ranks text
- How two result lists are merged fairly

## Three ways to search

| Mode | Finds chunks that | Good at | Weak at |
|---|---|---|---|
| Semantic | mean something similar | Questions in the customer's own words | Codes and rare terms |
| Keyword | share words with the question | Codes, names, exact terms | Different words for the same thing |
| Hybrid | do well in either list, or in both | Most questions | A code typed on its own |

```mermaid
flowchart LR
    Q[Question] --> E[Embedding] --> S[Semantic: top 20]
    Q --> K[Keyword: top 20]
    S --> M[Merge by position]
    K --> M
    M --> R[Top 5]
```

## How BM25 ranks

A chunk scores higher when:

- it contains more of the question's words
- those words are rare. "sewer" says more about a chunk than "policy"
- it repeats them, although each repeat counts less than the one before
- it is short, because a match in a long text is more likely to be chance

## How the lists are merged

A semantic score of 0.6 and a BM25 score of 7 can't be compared. Reciprocal Rank Fusion (RRF) ignores the scores and uses only the positions. Each list gives a chunk `1 / (60 + position)`, and the points are added. Qdrant counts positions from 0.

| Chunk | Semantic | Keyword | Hybrid score |
|---|---|---|---|
| First in both lists | 1/60 | 1/60 | 0.0333 |
| First in one, missing from the other | 1/60 | none | 0.0167 |

So agreement between the two methods counts for a lot. The score shows position only. It doesn't tell you how good a match is.

## Design and reasons

| Choice | Reason |
|---|---|
| Qdrant's full-text index with BM25 scoring | Works on the text already stored, with no extra vectors |
| `ingest` adds the index, also to an existing collection | Nobody needs to delete and rebuild the collection |
| English word forms: "leaks" also finds "leak" | Questions rarely use exactly the same form as the policy |
| Common words such as "the" are ignored | Every chunk contains them |
| Reciprocal Rank Fusion with `k` = 60 | The usual value. Qdrant's default of 2 gives the first few positions much more weight |
| 20 matches from each method are merged | A chunk just outside one top 5 can still win if the other list ranks it high |
| The minimum score of 0.25 applies to semantic matches, before merging | BM25 and hybrid scores use other scales |
| Keyword search has no minimum score | A chunk that shares no word with the question is never returned |
| `is_active = true` applies to every mode, and to both lists inside hybrid | An old chunk can't come back through another type of search |
| Hybrid is the default | It works well for most questions |

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Search\SearchMode.cs` | The three modes |
| `src\Rag.Core\Search\SearchService.cs` | Builds and runs the query for each mode |
| `src\Rag.Core\Storage\KeywordIndex.cs` | The full-text index and its word rules |
| `src\Rag.Core\Storage\ChunkStore.cs` | Now adds the index before storing chunks |
| `src\Rag.Cli\Commands\SearchOptions.cs` | Reads `--mode` and the question |
| `src\Rag.Cli\Commands\SearchCommand.cs` | Prints one list or three |
| `tests\Rag.Tests` | Tests for the filter, the index rules and the options. No Azure or Qdrant |
| `samples\02-hybrid-search.cs` | The three Qdrant queries in one file |

Start with the sample, which shows the three queries together. From slice 3 on, the merge itself is in `RankFusion.cs`, because an executive searches several collections and Qdrant can only merge within one.

## Steps to run

1. Start Qdrant, then add the keyword index:

   ```powershell
   docker compose up -d
   dotnet run --project src\Rag.Cli -- ingest
   ```

2. Search with the default, hybrid:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us "What does HO-110 cover?"
   ```

3. Compare all three modes:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us --mode all "My toilet overflowed because the sewer backed up"
   ```

4. Use one mode only: `semantic`, `keyword` or `hybrid`:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us --mode keyword "HO-120"
   ```

5. Run the sample and the tests:

   ```powershell
   dotnet run samples\02-hybrid-search.cs
   dotnet test --solution EnterpriseRag.slnx
   ```

## Expected output

Step 3, with the document title left out here. Slice 3 added `--user`. Scores may differ slightly.

```text
User:     US business user
Question: My toilet overflowed because the sewer backed up

===== Semantic =====
  score 0.331 | page 8 | 4.2 Water damage
  score 0.261 | page 12 | 5.1 General exclusions

===== Keyword =====
  score 7.877 | page 21 | 9.4 Optional cover you can add
  score 4.187 | page 8 | 4.2 Water damage
  score 2.396 | page 6 | 3.5 Additional living expenses
  score 2.003 | page 11 | 5.1 General exclusions

===== Hybrid =====
  score 0.0331 | page 8 | 4.2 Water damage
  score 0.0167 | page 21 | 9.4 Optional cover you can add
  score 0.0164 | page 12 | 5.1 General exclusions
  score 0.0161 | page 6 | 3.5 Additional living expenses
  score 0.0159 | page 11 | 5.1 General exclusions
```

The customer needs both 4.2 (water damage) and 9.4 (the optional water backup cover). Semantic search misses 9.4. Hybrid shows both at the top.

## Acceptance checks

Add `--user us` to each search.

| Check | How |
|---|---|
| Keyword search finds an exact code | `--mode keyword` with `HO-110`, `HO-120` or `HO-130`: 9.4 is first |
| Semantic search copes with different words | `--mode all "Where will my family sleep while the house is being rebuilt?"`: 3.5 is first in semantic, third in keyword |
| Hybrid makes up for a weak list | `--mode all "How long do I have to report a loss?"`: 8.1 is not in the keyword top 5, but first in hybrid |
| Slice 1's questions still work | The expected section is first in hybrid for all five |
| No duplicates | Run `ingest` twice. There are still 35 points |
| Tests pass | `dotnet test` ends with exit code 0 |

## Common questions

**Is hybrid search always better?**
No. It is a safe default, but some questions do better with one method. Search for just `HO-120`: keyword puts the right section first, and hybrid puts it third. A code alone has little meaning, so the semantic list is mostly noise, and hybrid trusts both lists equally. Ask "What does HO-120 cover?" and hybrid has it first again. For a code on its own, use `--mode keyword`.

**Why does `HO-120` also find chunks about `HO-100`?**
The index splits at the hyphen, into "ho" and "120". Every code contains "ho", so those chunks match weakly. "120" is rarer, so the right ones rank higher.

**Why does "Who won the football match?" return the deductible section?**
That section contains the word "matches", and keyword search doesn't know that it means something else. Semantic search returns nothing for this question. This is the price of finding exact words.

**What about "What is the capital of France?"**
No result in any mode. No chunk contains "capital" or "France", and the other words are ignored as common.

**Does keyword search call Azure?**
No. It compares words, so it needs no embedding.

**Why do I get "The keyword index is missing"?**
Your chunks were stored before slice 2. Run `ingest` once.
