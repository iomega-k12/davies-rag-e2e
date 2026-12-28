# Slice 1: First end-to-end path

**Status:** outline. Steps to run and expected output are added just before this slice is built.

## Goal

The slice 0 workflow, built properly in the shared library and console app for one simple US policy.

## What you will learn

- Splitting a document by its headings
- Caching LLM output to save money
- Moving from a demo to code you can test and reuse

## Design and reasons

| Choice | Reason |
|---|---|
| `gpt-5.4-mini` writes the policy text | More realistic than fixed text |
| The policy is about 20 pages long | Realistic, and long enough to test the search properly |
| The text is written section by section | One request may not reliably produce 20 pages |
| The text is cached in `data\content`, with a reset option | You pay for it once, and everyone works with the same document |
| One chunk per heading | Each chunk covers one complete topic |
| Each chunk stores its document, page and section | Results can show where they came from |

## Files involved

`src\Rag.Core`, `src\Rag.Cli`, `tests\Rag.Tests`, a new demo in `samples`, `data\us-policies`, `data\content`

## Acceptance checks

- A question returns the right section, with its document and page
- A second run makes no LLM calls unless you reset the cache
- Chunks start at headings

## Common questions

**What if a section is very long?**
It has to be split further. The size limit is decided when this slice is specified in full.
