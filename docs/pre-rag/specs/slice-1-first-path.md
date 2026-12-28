# Slice 1: First end-to-end path

**Status:** built

## Goal

The slice 0 workflow, built properly in the shared library and console app for one US home policy of about 20 pages.

## What you will learn

- Splitting a document by its headings
- Storing metadata, so a result shows where it came from
- Caching LLM output to save money
- Moving from a demo to code you can test and reuse

## The three commands

```mermaid
flowchart LR
    O[outline.json] --> G[generate]
    G --> T[Section texts] --> P[PDF + JSON file]
    P --> I[ingest] --> Q[(us_policies)]
    S[search] --> Q
```

| Command | What it does |
|---|---|
| `generate` | Writes missing sections with the LLM, then the PDF and its JSON file |
| `generate --reset` | Writes every section again |
| `ingest` | Reads the PDF, splits it, creates embeddings and stores them |
| `search --user us --mode semantic "question"` | Shows up to 5 of the closest chunks. Slice 2 added `--mode` and slice 3 added `--user`, so this now selects the search built here |

`ingest` never looks at the section texts. Real documents arrive as PDFs, without their source.

## Design and reasons

### Writing the policy

| Choice | Reason |
|---|---|
| One LLM request per section | One request may not reliably produce 20 pages |
| A fact sheet goes into every request | Sections are written separately, so they could contradict each other |
| Each section is checked for the facts it must mention | A section with a missing fact is tried once more, and never saved if it still fails |
| Each finished section is saved straight away | You pay for it once, and an interrupted run continues where it stopped |
| Four sections are written at the same time | Faster, without sending Azure too many requests |
| The outline, texts, PDF and JSON file are in Git | Everyone works with the same document |

### Reading and splitting

| Choice | Reason |
|---|---|
| A heading needs a section number **and** a larger or bold font | "1. Call the police" has a number, and a cover title has a large font. Neither is a heading |
| One chunk per section | Each chunk covers one complete topic |
| Sections over 400 words are split between paragraphs | Long chunks mix several topics. This limit keeps most sections whole |
| Every chunk starts with its headings | It still makes sense when you read it alone |
| The page footer is removed | Otherwise it would appear in the middle of the text |

### Storing and searching

| Choice | Reason |
|---|---|
| 17 metadata fields from the start | Later slices need them, and adding them later means loading everything again |
| Product details come from a JSON file beside the PDF | A folder can't tell you the product |
| Access comes only from the folder, through `folders.json` | One place decides who sees a document |
| The Qdrant address can be set in `.env` with `QDRANT_HOST` and `QDRANT_PORT` | The defaults suit your own machine. The container in slice 6 needs another host name |
| Embeddings are created before old chunks are deleted | If Azure fails, the stored chunks stay as they were |
| `is_active = true` is always part of the search | Callers can't forget it or turn it off |
| Matches that score below 0.25 are left out | Vector search always finds something. Without a minimum, a football question returns insurance text |

The full list of fields is in the [technical requirements](../technical-requirements.md#storage-and-metadata).

Access control was added in [slice 3](slice-3-access-control.md), together with the first restricted document. `generate` and `ingest` now also handle the documents added there.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Configuration` | Settings, folder rules and paths |
| `src\Rag.Core\Generation` | Outline, LLM text and PDF |
| `src\Rag.Core\Parsing` | Reads lines from a PDF |
| `src\Rag.Core\Chunking` | Finds headings and splits the text |
| `src\Rag.Core\Embeddings` | Turns text into vectors |
| `src\Rag.Core\Storage` | The 17 fields, and writing to Qdrant |
| `src\Rag.Core\Search` | Search with its fixed filter |
| `src\Rag.Core\Pipeline` | Runs the ingest steps in order |
| `src\Rag.Cli` | One file per command, and `folders.json` |
| `tests\Rag.Tests` | Tests that never call Azure or Qdrant |
| `samples\01-chunking.cs` | Fixed-size and heading chunks side by side |
| `data\content\us-home` | `outline.json`, and one text file per section |
| `data\us-policies` | The PDF and its JSON file |

A good reading order is `IngestPipeline.cs`, then each class it uses.

## Steps to run

Do the setup in [slice 0](slice-0-foundation.md#steps-to-run) first. `generate` and the tests create PDFs with Windows fonts. `ingest` and `search` don't need them.

1. Start Qdrant:

   ```powershell
   docker compose up -d
   ```

2. Check the policy. It is already in the repository, so this makes no LLM calls:

   ```powershell
   dotnet run --project src\Rag.Cli -- generate
   ```

3. Store it:

   ```powershell
   dotnet run --project src\Rag.Cli -- ingest
   ```

4. Ask something:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us --mode semantic "What is the limit for stolen jewelry?"
   ```

5. Compare the two ways to split:

   ```powershell
   dotnet run samples\01-chunking.cs
   ```

6. Run the tests:

   ```powershell
   dotnet test --solution EnterpriseRag.slnx
   ```

## Expected output

Scores may differ slightly.

```text
Northwind Mutual Home Insurance Policy (HO-100)
  Text: 32 sections, 0 LLM calls
  PDF:  already up to date
```

```text
Added     us-policies/us-home.pdf: version 1, 21 pages, 35 chunks
```

Later slices added more documents, so you will see more lines than these.

```text
User:     US business user
Question: What is the limit for stolen jewelry?

===== Semantic =====
  score 0.609 | Northwind Mutual Home Insurance Policy | page 6 | 3.4 Special limits for valuables
  ...
  score 0.533 | Northwind Mutual Home Insurance Policy | page 9 | 4.4 Theft and vandalism
  ...
```

There are 35 chunks for 32 sections: one for the cover, and section 5.1 is long enough to need three.

## Acceptance checks

| Check | How |
|---|---|
| No LLM calls the second time | Run `generate`. It reports 0 calls |
| No duplicates | Run `ingest` twice. The dashboard shows the same number of points in `us_policies` both times |
| The right section is found | Ask the questions below with `--user us --mode semantic`, then open the PDF at the page shown |
| Chunks start at headings | Look at `text` in the `us_policies` collection in the [dashboard](http://localhost:6333/dashboard) |
| Tests pass | `dotnet test` ends with exit code 0 |

| Question | Expected section | Answer |
|---|---|---|
| How much do I pay myself when hail damages my roof? | 4.3 or 7.1 | $2,500 |
| Is flood damage covered? | 4.2 | No |
| How long do I have to report a loss? | 8.1 | 30 days |
| What is the limit for stolen jewelry? | 3.4 | $1,500 |
| How much notice do you give before not renewing my policy? | 9.3 | 45 days (the auto policy's renewal section may come first, with 30 days) |
| Who won the football match? | None | "No relevant results" |

## Common questions

**In the comparison, the fixed-size chunk has the higher score. Isn't it better, then?**
Not necessarily. For the flood question it scores 0.712 against 0.663, because it happens to contain less unrelated text. But read it: it starts partway through a section, ends in the middle of a sentence, and doesn't say which section it came from. The heading chunk is complete and can be cited. One question can't decide which method is better. Slice 6 measures search quality with 30 questions, but only for the heading chunks.

**Why does the heading chunk mention mold and vacant homes when I asked about flood?**
The LLM added related facts to that section. Real policies do this too, and it lowers the score a little.

**How was the minimum score of 0.25 chosen?**
From a few questions: unrelated ones scored below 0.16, and the best match for real ones above 0.56. It is valid for this embedding model only. Slice 6 checked it with 35 questions and kept it. It can't detect everything. Before the auto policy was added in slice 4, "Does this policy cover my car if I crash it?" returned home insurance text, with scores around 0.5.

**What if a section is very long?**
Above 400 words it is split between paragraphs, and each part repeats the headings. A single paragraph over the limit is split between sentences.

**What does the page number mean when a section covers two pages?**
It is the page where the chunk starts.

**I changed the outline, but nothing happened. Why?**
Finished sections are reused. Delete the text files of the sections you changed and run `generate`. If you changed only a title, delete the PDF instead.

**Why isn't the PDF created again each time?**
Two PDFs with the same content still have different file hashes. From slice 6 on, a new hash means a changed document, so an unchanged policy must keep its file.

**Why can't PDF text simply be copied out?**
A PDF stores characters and positions, not paragraphs. While building this slice, "1 Events" was read as "1Events", and "re-enter" at the end of a line became "re- enter". The reader and chunker handle both, and tests check them.
