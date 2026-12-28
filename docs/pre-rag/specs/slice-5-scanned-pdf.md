# Slice 5: Scanned PDF

**Status:** outline. Steps to run and expected output are added just before this slice is built.

## Goal

Make a scanned US policy searchable.

## What you will learn

- The difference between a text PDF and a scanned one
- What OCR does well, and where it makes mistakes

## Design and reasons

| Choice | Reason |
|---|---|
| The scanned PDF has 6 pages | Enough to test OCR across several pages |
| It is an older home policy | A realistic reason for a scan, and it can be compared with the current one |
| Tesseract | Free, and runs on your own machine |
| Fixed-size chunks with overlap | OCR text has no reliable headings to split on |

## Files involved

`src\Rag.Core`, `tests\Rag.Tests`, a new demo in `samples`, one scanned PDF in `data\us-policies`

## Acceptance checks

- The app recognises that the PDF has no text and uses OCR
- A question finds text from the scanned document

## Common questions

**Why not use OCR for every PDF?**
It is slower and makes mistakes. When a PDF already contains text, reading it directly is exact.
