# Slice 2: Keyword and hybrid search

**Status:** outline. Steps to run and expected output are added just before this slice is built.

## Goal

Search by meaning, by exact words, or by both, and compare the results side by side.

## What you will learn

- When semantic search fails, and why keyword search helps
- How BM25 ranks text
- How two result lists are merged fairly

## Design and reasons

| Choice | Reason |
|---|---|
| Qdrant's full-text index with BM25 scoring | Works on the text already stored, with no extra vectors |
| Reciprocal Rank Fusion for hybrid search | Uses positions, not scores. BM25 and cosine scores can't be compared directly |

The minimum score from slice 1 (0.25) applies to semantic scores only. BM25 and hybrid scores use other scales, so how to handle weak matches there must be decided when this slice is specified.

## Files involved

`src\Rag.Core`, `src\Rag.Cli`, `tests\Rag.Tests`, a new demo in `samples`

## Acceptance checks

- Keyword search finds an exact policy code
- Semantic search finds a passage that uses different words from the question
- One command shows all three result lists for the same question

## Common questions

**Is hybrid search always better?**
No. It is a safe default, but some questions do better with one method. That is why we compare them.
