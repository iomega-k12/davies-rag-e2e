# 004: Slice 3

**Date:** 2026-12-28 | **Outcome:** slice 3 built, waiting for review.

## Prompts

| Prompt | Outcome |
|---|---|
| "show me the commands for testing slice 2" | Commands with expected results |
| "let's go ahead with the next slice (metadata filtering and role based access control)" | Seven questions asked, then the design was approved |
| "can you update 03-access-control.cs to introduce product based metadata filtering?" | Second part added to the sample: the executive with each product, and a US user who asks for travel and gets nothing |

## Questions and decisions

| Question | Decision |
|---|---|
| How are results from three collections shown? | One merged list. The merge moved from Qdrant to C# |
| How does search know who is asking? | `--user` is required, with no default |
| Which optional filters? | Product and category |
| Which financial report? | An annual report |
| What does a user see for a category they may not access? | "No relevant results", the same as for one that doesn't exist |
| What does the sample show? | Safe and unsafe search. The product filter was added after the first review |
| Which insurer? | One group, Northwind Mutual, in both regions |

## Found while building

| Finding | Action |
|---|---|
| A user without a region would have counted as "all regions" | Region is now required, and only `All` means all |
| The LLM invented a 2024 profit in section 1.1 of the report, then wrote "$?" | The brief in the outline was made clearer. One phrase was corrected by hand |
| The page format setting never took effect, so the "Letter" PDFs were A4 | Fixed. The annual report is Letter. `us-home.pdf` is still A4, because it was agreed not to change that file |
| Exact words required by the writer catch missing facts, not invented ones | New texts were compared with the fact sheets by a separate script |

## Checks

| Check | Result |
|---|---|
| Automated tests | 59 of 59 passed |
| 14 questions, 3 users, 3 modes | No restricted result |
| Annual report chunk placed in `us_policies` | Hidden from the US user, visible to the executive. Removed afterwards |
| US results compared with slice 2 (10 questions, 3 modes) | Same results in the same order. One score differed by 0.001 |
| PDF in an unknown folder | Skipped, the others were stored |
| `ingest` twice | 35, 35 and 34 points, no duplicates |
| Page size, and three pages of each new PDF by eye | Correct |
