# Slice 3: Categories and access control

**Status:** outline. Steps to run and expected output are added just before this slice is built.

## Goal

Add EU policies and financial reports, and make sure each user finds only what they are allowed to see. Then narrow a search to one product.

## What you will learn

- Filtering a search with metadata
- The difference between a filter for convenience and a filter for security
- Why access rules belong in the search code, not in the user interface

## Design and reasons

| Choice | Reason |
|---|---|
| The new EU and financial PDFs are about 20 pages each | Realistic, like the US policy from slice 1 |
| The simple EU policy covers travel, not home | With US home and EU travel, there are two products to filter between |
| The product filter is optional | It narrows the results. It never replaces the access rules |
| Three collections | Restricted documents are kept apart from the rest |
| Access comes from the PDF's folder | One simple rule. Files in unknown folders are rejected |
| The search library always applies the rules | A caller can't forget them |
| Simulated users | You can test every role without setting up sign-in |

The rules are in the [business requirements](../business-requirements.md#access-rules).

## Files involved

`src\Rag.Core`, `src\Rag.Cli`, `tests\Rag.Tests`, a new demo in `samples`, `data\eu-policies`, `data\financial`

## Acceptance checks

- No simulated user gets a restricted result with any search type
- The same question gives different results for different users
- An executive can limit a search to home or travel policies
- A product filter never shows a user something they may not see
- A PDF in an unknown folder is rejected

## Common questions

**Why not let the AI assistant decide what to show?**
A model can be tricked or make mistakes. Text a user may not see should never reach it.
