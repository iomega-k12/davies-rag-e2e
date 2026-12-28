# 007: Slice 6

**Date:** 2026-12-28 | **Outcome:** slice 6 built and committed. It is the last slice of Stage A.

## Prompts

| Prompt | Outcome |
|---|---|
| "let's complete the next slice and close it" | Slice 5 committed, then slice 6 designed, approved and built |

## Questions and decisions

| Question | Decision |
|---|---|
| When are slices 5 and 6 committed? | Slice 5 before starting, slice 6 after the review |
| How is the next run worked out? | With the Cronos package (MIT) |
| What does `docker compose up -d` start? | Only Qdrant. The pipeline needs `--profile pipeline` |
| Where is the quality test? | In an `evaluate` command, with the questions in `data\evaluation` |
| A sample for this slice? | No |

## Found while building

| Finding | Action |
|---|---|
| The TesseractOCR package does contain Linux files. The requirements said it didn't | Requirements corrected. The image only adds a few Ubuntu libraries |
| Comparing only the PDF would miss a new title or access rule | Both are compared too |
| With hidden copies of every document, 2 of 30 keyword result lists changed their order | Described in the spec. Purging removes the effect |
| Hybrid search reaches the quality target exactly, with no margin | Reported, and nothing was tuned. Ideas for Stage B are in the spec |

## Checks

| Check | Result |
|---|---|
| Automated tests | 117 of 117 passed |
| Add, change, change back, delete, restore, purge, force | Correct at every step, in a temporary Qdrant |
| The same with Azure blocked, where no call is expected | Worked, so those steps make no Azure calls |
| Azure fails while a PDF is being updated | The old version stayed visible |
| Damaged PDF, unknown folder, missing data folder | Reported, and nothing was hidden |
| Two visible versions after an interrupted run | Repaired by the next run |
| Container and Windows compared | All 389 chunks identical, including the scan |
| Container | Ran on its schedule, can't write to `data`, stopped in 0.3 seconds, no secrets in its log |
| `ingest` on the existing data | 10 unchanged |
| `evaluate`, run twice | 27 of 30 with hybrid, 0.35 and 0.36 seconds, no restricted results |
