# 002: Slice 1

**Date:** 2026-12-28 | **Outcome:** slice 1 built, waiting for review.

Work continued with Claude Code. Slice 0 was built with GitHub Copilot.

## Prompts

| Prompt | Outcome |
|---|---|
| "can you refer the below as I shall be continuing the build which was initiated by GitHub copilot?" (with a handover brief) | Files read, understanding summarised, contradictions listed, questions asked |
| "can you always ask me questions in MCQs (multiple-choice questions) in the UI, so I can choose my option quickly, instead of prose style" | All later questions asked that way |
| "can you list me those metadata fields (just column name)" | 15 fields listed |
| "do you recommend to add policy related product details also as part of the metadata, so metadata filtering can be demonstrated that belongs to specific product as well?" | Yes. Two product fields added, filter planned for slice 3 |
| "how many files are you going to generate to showcase this slice 1? [...] I want to make sure that the code is modularized rather being dumped into a single file." | File list agreed: one class per file, one folder per workflow step |
| "from where are you referring qdrant specific endpoint details in .env file? have you hardcoded anywhere?" | It was hardcoded in the console app. Moved to optional settings in `.env`. The slice 0 sample is unchanged |
| "give me those 3 commands [...] 3 sample questions, which return results, and a question which does not return results" | Every question returned something, so a minimum score of 0.25 was added |

## Questions and decisions

### Open items from stage A

| Item | Decision |
|---|---|
| TR-33: where are file hashes stored? | In Qdrant |
| TR-43: can callers switch off the filters? | Never |
| NFR-11: who can reach Qdrant? | The local machine only |
| NFR-14: which licences are allowed? | Free, permissive ones only |

### Slice 1

| Question | Decision |
|---|---|
| Size limit before a section is split | 400 words, between paragraphs, repeating the heading |
| How to recognise headings | Section number and font together |
| How to keep facts consistent | A fixed fact sheet in every request |
| What goes into Git | The outline, cached text, PDF and JSON file |
| What the sample shows | Fixed-size and heading chunks side by side |
| Do tests call Azure? | No |
| Console app | Three commands: `generate`, `ingest`, `search` |

### Product metadata

| Question | Decision |
|---|---|
| Which fields? | The 15 agreed ones, plus `product_type` and `product_code` |
| When is the filter shown? | Slice 3 |
| Where do product details come from? | A JSON file beside each PDF |
| Which products? | Home, auto and travel |
| Order (simple, moderate, complex) | US: home, auto, travel. EU: travel, home, auto |

## Contradictions found in the slice 0 documents

| Contradiction | Result |
|---|---|
| TR-43 and NFR-11 were "proposed" but already treated as settled elsewhere | Confirmed |
| The slice 1 outline stored 3 fields, the technical requirements 15 | All fields stored from slice 1 |
| BR-01 placed financial reports in slice 1 | Now says "all documents by slice 5" |
| "Everyone works with the same document", but nothing said it was in Git | TR-16 added |
| With the same product order in both regions, slice 3 would have had only home policies to filter | Order changed for the EU |

## Found while building

| Finding | Action |
|---|---|
| PdfPig's default word finder reads "1 Events" as "1Events", so chapter headings were missed | The nearest-neighbour word finder is used instead |
| A word broken after a hyphen came back as "re- enter". Codes such as `HO-110` could break the same way | Joined again in the chunker, with a test |
| Building the same PDF twice gives different file hashes | `generate` leaves an unchanged PDF alone. Important for slice 6 |
| For the sample question, the fixed-size chunk scores higher (0.712) than the heading chunk (0.663) | Explained in the specification. Quality is measured in slice 6 |
| Writing the sections one by one would be slow | Four are written at a time |

## Changes from the approved file list

Three small files were added to `Rag.Core`: `RagException.cs` (errors the user can fix), `JsonFile.cs` (reads and writes JSON) and `ProjectPaths.cs` (finds the repository folders). `Rag.Tests.csproj` also changed, to import xUnit in one place.

## Checks

| Check | Result |
|---|---|
| Automated tests | 29 of 29 passed |
| Second `generate` | 0 LLM calls, same PDF |
| PDF | 21 pages. Four were checked by eye: no green text |
| Second `ingest` | Still 35 points |
| Text after the PDF round trip | Same words as the source in all 32 sections |
| 5 questions with known answers | Right section in the top 2 each time |
| Chunk marked inactive | Gone from search, back after `ingest` |
| Qdrant stopped | Clear message |
| Key and endpoint in files that Git would include | None found |
