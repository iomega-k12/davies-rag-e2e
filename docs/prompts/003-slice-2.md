# 003: Slice 2

**Date:** 2026-12-28 | **Outcome:** slice 2 built, waiting for review.

## Prompts

| Prompt | Outcome |
|---|---|
| "Let's go ahead with slice 2 ... do you need any inputs from my side?" | Four questions asked, then the design was approved |

## Questions and decisions

| Question | Decision |
|---|---|
| Default search | Hybrid. `--mode` selects semantic, keyword, hybrid or all |
| Weak matches | Semantic keeps its 0.25 minimum, applied before merging. Keyword needs at least one shared word |
| Word matching | English word forms, common words ignored |
| What the sample shows | Qdrant does everything. Merging by hand was recommended, because the sample is close to `search --mode all`, but not chosen |
| Merge constant `k` | 60, part of the approved design |

## Found while building

| Finding | Action |
|---|---|
| For `HO-120` or `HO-130` alone, hybrid ranks section 9.4 third. Keyword ranks it first | Explained in the specification and listed as a risk for slice 6. A full question works |
| "Who won the football match?" now returns the deductible section, which contains "matches" | Accepted limit of keyword search, explained in the specification |
| Qdrant's merge counts positions from 0, so the best possible score is 2/60 | Explained in the specification |

## Changes from the approved file list

- `SearchOptions.cs` was added to `Rag.Cli`, to keep reading the options separate from searching. Its tests are in `SearchOptionsTests.cs`, not `SearchCommandTests.cs`.
- `Rag.Cli.csproj` changed so the tests can use that class.
- `--mode all` leaves out the chunk text, so the three lists fit together on the screen.

## Checks

| Check | Result |
|---|---|
| Automated tests | 47 of 47 passed |
| `ingest` twice | 35 points, all in the keyword index |
| Search before the index existed | Clear message to run `ingest` |
| Three codes, keyword | Section 9.4 first each time |
| Slice 1's five questions, hybrid | Expected section first each time |
| Chunk marked inactive | Gone from all three modes, back after `ingest` |
