# Slice 4: Tables

**Status:** built

## Goal

Find figures inside tables without losing which row and column they belong to.

## What you will learn

- Why plain text extraction breaks tables
- How table-aware chunking keeps figures meaningful
- How to check a table reader against known answers

## The problem

A PDF has no tables. It has lines, and words at certain positions. Read as plain text, a table row becomes:

```text
Aged 21 to 24 €800 €1,100 €500 €800
```

Which amount applies to the Premium plan? You can't tell, and neither can a language model. This slice stores the same row like this:

```text
Aged 21 to 24 | Standard plan / Partner garage: €800 | Standard plan / Other garage: €1,100 | Premium plan / Partner garage: €500 | Premium plan / Other garage: €800
```

## How it works

```mermaid
flowchart LR
    P[PDF page] --> T[Tabula finds the cells by their borders]
    P --> W[PdfPig finds the words]
    T --> R[Rows and columns]
    W --> R
    R --> C[One line per row, with column names]
    C --> K[Own chunk, strategy table]
```

The words inside a table are removed from the normal text, so no figure is stored twice.

## Documents

Six new PDFs of 17 or 18 pages, with 62 tables and 2,000 cells:

| Level | US | EU | Financial |
|---|---|---|---|
| Moderate: one header row | Auto, `AU-100` | Home, `HO-200` | Claims and reserves report |
| Complex: two header rows, and long tables over two pages | Travel, `TR-200` | Auto, `AU-200` | Segment results |

Their texts were written by Claude instead of `gpt-5.4-mini`. The figures in the tables are fixed data in each `outline.json`.

> **Careful:** `generate --reset` deletes the texts of **all** documents and writes them again with `gpt-5.4-mini`. Use Git to get the originals back.

## Design and reasons

| Choice | Reason |
|---|---|
| Tabula finds cells, PdfPig supplies the words | Tabula has a known problem with losing spaces between words |
| The column name is written beside every figure | A figure without its column has no meaning, and a chunk must make sense alone |
| Two header rows become one name, such as `2025 / Premium` | "Premium" appears once for each year |
| A table that continues on the next page is joined | The rest of it would otherwise lose its title |
| A table gets its own chunk, with the headings and its title | Its figures don't get diluted by the text around it |
| A table over 400 words is split between rows | A row must stay complete |
| `chunk_strategy` is `table` or `heading` | You can see how each chunk was made |
| The search command shows table chunks in full | The figure you need may be in any row |
| `generate` rejects amounts, percentages and codes that aren't in the outline | In slice 3, the LLM invented a profit figure |

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Parsing\TableReader.cs` | Finds tables on a page |
| `src\Rag.Core\Parsing\PdfReader.cs` | Separates tables from text, and joins tables over two pages |
| `src\Rag.Core\Parsing\WordLines.cs`, `ParsedTable.cs` | Lines from words, and the table that was read |
| `src\Rag.Core\Chunking\TableChunker.cs` | Writes and splits the rows |
| `src\Rag.Core\Chunking\HeadingChunker.cs` | Puts each table in its section |
| `src\Rag.Core\Generation\FigureChecker.cs` | Finds invented figures |
| `src\Rag.Core\Generation\DocumentOutline.cs`, `DocumentPdfBuilder.cs` | Tables in the outline and in the PDF |
| `samples\04-tables.cs` | Plain text and table reading side by side |
| `data\content`, `data\us-policies`, `data\eu-policies`, `data\financial` | The six new documents |

Start with `TableChunker.cs`, then `TableReader.cs`.

## Steps to run

1. Start Qdrant and store all the documents. This takes about 30 seconds:

   ```powershell
   docker compose up -d
   dotnet run --project src\Rag.Cli -- ingest
   ```

2. Compare the two ways to read a table:

   ```powershell
   dotnet run samples\04-tables.cs
   ```

3. Ask for figures:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us "What is the hail deductible for my car with the medium option?"
   dotnet run --project src\Rag.Cli -- search --user eu "How much is towing abroad with the Premium plan?"
   dotnet run --project src\Rag.Cli -- search --user exec "What was the combined ratio of EU travel in 2025?"
   ```

4. Run the tests:

   ```powershell
   dotnet test --solution EnterpriseRag.slnx
   ```

## Expected output

Step 1:

```text
Added     eu-policies/eu-auto.pdf: version 1, 18 pages, 48 chunks
Added     eu-policies/eu-home.pdf: version 1, 17 pages, 48 chunks
Added     eu-policies/eu-travel.pdf: version 1, 20 pages, 35 chunks
Added     financial/annual-report.pdf: version 1, 21 pages, 34 chunks
Added     financial/claims-report.pdf: version 1, 17 pages, 45 chunks
Added     financial/segment-results.pdf: version 1, 18 pages, 44 chunks
Added     us-policies/us-auto.pdf: version 1, 18 pages, 46 chunks
...
Added     us-policies/us-home.pdf: version 1, 21 pages, 35 chunks
Added     us-policies/us-travel.pdf: version 1, 18 pages, 45 chunks
Done: 10 added
```

The tenth document is the scanned policy from slice 5.

Step 3:

| User | First result | Row to look for |
|---|---|---|
| `us` | Auto policy, 6.3 | `Hail`: medium option $500 |
| `eu` | Motor policy, 7.1 | `Towing`: abroad, Premium €800 |
| `exec` | Segment results, 3.2 | `EU travel`: combined ratio 2025 is 91.6% |

## Acceptance checks

| Check | How |
|---|---|
| Figures keep their row and column | Step 3 |
| A table over two pages stays together | `--user exec "US auto claims in the third quarter of 2024"` finds `US auto, quarter 3` on the second page of its table, with claims of $89m in 2024 |
| Text around the tables is still found | `--user us "Is a battery in an electric vehicle covered after an accident?"` finds the auto policy, 3.3 |
| Each user still sees only their own documents | Ask the questions of step 3 as another user |
| No duplicates | Run `ingest` twice. The number of points stays the same |
| An invented figure is rejected | Add "It costs $999." to `data\content\us-auto\1.1.md` and run `generate`. It names the section and the figure. Undo the change afterwards |
| Tests pass | `dotnet test` ends with exit code 0 |

## Common questions

**What if Tabula can't read a complex table?**
There is no fallback, by choice. With these documents, all 2,000 cells were read correctly. That isn't a promise for real documents, because these tables all come from one program and have clear borders.

**Which tables won't work?**
Tables without visible borders aren't found, and are read as plain text. Cells merged over several rows in the body of a table aren't tested. Other tools solve this with a vision model, which costs more and can misread figures.

**In the sample, both ways have almost the same score. What is the benefit?**
Search finds both. The difference is what you can do with the result. In the plain text, the column names are far from the figures, so an answer could easily quote the wrong plan.

**Why does a table sometimes come second?**
The text above it is about the same subject and is often first. Look at the first few results, not only at one. In slice 6, the right chunk is first for 20 of 30 questions and in the top 5 for 27.

**Does the figure check prove that a text is correct?**
No. It only finds figures that exist nowhere in the outline. A real figure used in the wrong sentence isn't noticed. Time limits, such as "30 days", aren't checked either.

**I corrected a text, but the PDF didn't change. Why?**
`generate` keeps an existing PDF when no text was missing. Delete the PDF and run `generate` again.
