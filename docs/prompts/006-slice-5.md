# 006: Slice 5

**Date:** 2026-12-28 | **Outcome:** slice 5 built, waiting for review together with slice 4.

## Prompts

| Prompt | Outcome |
|---|---|
| "how do we generate scanned pdf? can you generate the scanned pdfs the way you generated table PDFs?" | Yes. Claude wrote the text and turned each page into an image |
| "add the title to the scanned chunks" | Added to the text and the embedding first, which made semantic search worse. Then left out of the embedding |
| "go ahead with slice 4 and 5 now" | After slice 4 was committed, six questions were asked and the design was approved |

## Questions and decisions

| Question | Decision |
|---|---|
| How does the app use Tesseract? | `TesseractOCR` package 5.5.11 |
| Where is the language file? | In Git, in `data\tessdata`. The small ("fast") English file, 4 MB, Apache licence |
| How realistic is the scan? | Slightly imperfect |
| What about limits that differ from today's policy? | Both are shown, and the title says "2009 edition" |
| How is the PDF made? | Once, with a temporary script. The app needs no extra package |
| What does the sample show? | OCR text compared with the original |
| The title made semantic search worse. What now? | Keep it in the stored text, and leave it out of the embedding |

## Found while building

| Finding | Action |
|---|---|
| PdfPig gives the image of each page directly | No package is needed to turn pages into images |
| Tesseract printed its own notes on the screen | Turned off |
| "within 1 year" was read as "within \| year" | Not corrected. Described in the spec |
| Questions that mention the year 2009 don't find the scan reliably, because the year is only in the title | The title now starts every scanned chunk |
| The title made semantic search for the scan worse: 3 of 8 questions instead of 8 | The title was left out of the embedding, which brought it back to 8 of 8 |
| For "Will home insurance prices go up?", the scan now comes before the annual report for the executive | Expected results in slices 2 and 3 updated |

## Checks

| Check | Result |
|---|---|
| Tesseract tested on .NET 10 before building | Worked |
| Automated tests | 93 of 93 passed |
| OCR compared with the original | 97.1% of words, and all 39 amounts, percentages, codes and phone numbers |
| 8 questions about the scan | In the top 5 for all 8 with hybrid and semantic, and for 6 with keyword |
| Slice 4's 19 figure questions | Same results as before |
| 22 questions, 3 users, 3 modes, 10 documents | No restricted result |
| `ingest` twice | 135 points in `us_policies` both times |
