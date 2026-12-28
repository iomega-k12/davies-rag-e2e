# Slice 4: Tables

**Status:** outline. Steps to run and expected output are added just before this slice is built.

## Goal

Find figures inside tables without losing which row and column they belong to.

## What you will learn

- Why plain text extraction breaks tables
- How table-aware chunking keeps figures meaningful

## Design and reasons

| Choice | Reason |
|---|---|
| Tabula on top of PdfPig | PdfPig gives words and positions. Tabula rebuilds rows and columns |
| Column headers repeated in every table chunk | A figure without its header has no meaning |
| Moderate and complex PDFs are about 20 pages each | Complexity comes from the tables, not from the length |
| US: auto (moderate) and travel (complex). EU: home (moderate) and auto (complex) | Both regions end up with the same three products |
| Table figures from fixed data | Tests can compare results with known answers |

## Files involved

`src\Rag.Core`, `tests\Rag.Tests`, a new demo in `samples`, moderate and complex PDFs in all three `data` folders

## Acceptance checks

- Known figures are found with the right row and column
- Tables that continue on a second page keep their headers
- Text around the tables is still found

## Common questions

**What if Tabula can't read a complex table?**
This is the main risk of the project, and there is no fallback by choice. The tests here will show how well it works.
