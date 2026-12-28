# 005: Slice 4

**Date:** 2026-12-28 | **Outcome:** slice 4 built and committed. It will be reviewed together with slice 5.

## Prompts

| Prompt | Outcome |
|---|---|
| "let's complete the next slice" | Questions asked, then the design was approved |
| "can you use generate those PDFs by yourself instead of gpt 5.4 mini?" | Claude wrote the texts of the six new documents, with no LLM calls from the app |
| "can we go ahead and implement the next slice also along with this? what's the con?" | One after the other: slice 4 is committed first, then slice 5 gets its own questions and design |
| "how do we generate scanned pdf? can you generate the scanned pdfs the way you generated table PDFs?" | Yes, in slice 5 |
| "go ahead with slice 4 and 5 now" | Slice 4 started |

## Questions and decisions

| Question | Decision |
|---|---|
| How are table rows stored? | One line per row, with the column names |
| How are invented figures caught? | An automatic check in `generate` |
| What makes a table complex? | Two header rows, and tables over two pages. Not merged rows or tables without borders |
| Which financial reports? | Claims and reserves (moderate), results by segment (complex) |
| What does the sample show? | Plain text and table reading side by side |
| When is it reviewed? | After slice 5. Slice 4 is committed first |

## Found while building

| Finding | Action |
|---|---|
| Tabula reported merged header cells with their full width | The position of a cell decides its columns |
| The figure check found figures in the new texts that weren't in their fact sheets, such as a 30% cap on discounts | Facts added |
| The home policy's worked examples weren't in its fact sheet | Facts added to its outline. Its text and PDF are unchanged |
| A draft said the Essential travel plan pays $6,000, above its own limit of $5,000 | Corrected. The figure check can't find this kind of mistake |
| The app printed `?` instead of `€` when its output was redirected | The console output is now UTF-8 |
| A comment in sample 03 said the US user can't see any travel policy | Corrected, because there is now a US travel policy |

## Checks

| Check | Result |
|---|---|
| Table reading tested before writing any documents | Plain, two header rows and two pages all worked |
| Automated tests | 80 of 80 passed |
| Every table cell in the six PDFs compared with its fixed data | 2,000 cells, none wrong |
| Totals in the reports compared with the annual report | They agree |
| Chunks of the three older PDFs before and after the change | Identical |
| 19 questions with known answers, 3 modes | In the top 3 for all 19 with hybrid, 18 with keyword and 17 with semantic |
| 22 questions, 3 users, 3 modes | No restricted result |
| Annual report chunk placed in `us_policies` | Hidden from the US user. Removed afterwards |
| `ingest` twice | 126, 131 and 123 points both times |
