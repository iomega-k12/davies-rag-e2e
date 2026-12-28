# Slice 5: Scanned PDF

**Status:** built, waiting for review

## Goal

Make a scanned US policy searchable.

## What you will learn

- The difference between a text PDF and a scanned one
- What OCR (optical character recognition) does well, and where it makes mistakes
- Why old documents can give wrong answers even when search works

## The problem

A scan is a photograph of a page. You can read it, but the PDF contains no letters, only an image. Every step so far depends on letters, so without OCR the document would be invisible.

## How it works

```mermaid
flowchart LR
    P[PDF] --> D{Any text?}
    D -->|Yes| H[Read text and tables<br/>split by heading]
    D -->|No, only images| O[Tesseract reads each image]
    O --> F[Split by fixed size<br/>with overlap]
    H --> E[(Qdrant)]
    F --> E
```

## The document

`us-home-2009.pdf` is a 6-page home policy, form `HO-90`, from 2009. Its pages are slightly tilted, grey and speckled. Some of its limits differ from today's:

| | 2009 edition, `HO-90` | Current policy, `HO-100` |
|---|---|---|
| Theft of jewelry and watches | $1,000 | $1,500 |
| Standard deductible | $500 | $1,000 |
| Time to report a loss | 60 days | 30 days |

Its original text is in `data\content\us-home-2009\original.txt`, so you can compare. Real scans don't come with one. `ingest` never reads this file, and `generate` doesn't create this PDF.

## Design and reasons

| Choice | Reason |
|---|---|
| OCR only when a PDF has no text at all | Reading text directly is exact and much faster |
| Pages without text in an otherwise normal PDF are reported | Leaving them out silently would hide missing content |
| Tesseract, through the `TesseractOCR` package | Free, runs on your own machine, and nothing to install on Windows |
| The language file is in Git, in `data\tessdata` | It works offline, and everybody gets the same result |
| 250 words for each chunk, with 40 repeated | OCR gives no reliable headings to split on. The overlap keeps a sentence complete that would be cut in half |
| Every stored chunk starts with the document's title | Scanned chunks have no headings, so nothing else says which edition they come from |
| The title is left out of the embedding | The same words in every chunk would hide what each one is about |
| `section` is "Scanned page 3" | It tells the reader where to look, and that the text comes from a scan |
| Both policies are shown, and the title says "2009 edition" | People may need the old one, but must see which policy an amount comes from |
| Mistakes aren't corrected | You should see what OCR really gives you |

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Parsing\OcrReader.cs` | Takes the images out of the PDF and reads them |
| `src\Rag.Core\Parsing\ParsedDocument.cs` | `IsScanned` decides whether OCR is needed |
| `src\Rag.Core\Chunking\FixedSizeChunker.cs` | Splits by number of words |
| `src\Rag.Core\Pipeline\IngestPipeline.cs` | Chooses between the two ways |
| `samples\05-ocr.cs` | OCR text compared with the original |
| `data\us-policies\us-home-2009.pdf` and `.json` | The scan, its title and code |
| `data\tessdata` | Tesseract's English language file and its licence |

## Steps to run

1. See what OCR gets right and wrong. This needs neither `.env` nor Qdrant:

   ```powershell
   dotnet run samples\05-ocr.cs
   dotnet run samples\05-ocr.cs -- 4
   ```

2. Store all the documents:

   ```powershell
   docker compose up -d
   dotnet run --project src\Rag.Cli -- ingest
   ```

3. Ask about the old policy:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us "Does the old policy cover a dog that has bitten someone before?"
   dotnet run --project src\Rag.Cli -- search --user us "Who pays for flood insurance from the federal government?"
   ```

4. See the old and the current policy together:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us "What was the deductible in the 2009 edition?"
   ```

5. Run the tests:

   ```powershell
   dotnet test --solution EnterpriseRag.slnx
   ```

## Expected output

Step 1, shortened:

```text
Normal reading: 6 pages, 0 lines of text
OCR:            page 2, Tesseract is 91% sure

ARTICLE [4,|4.] THE DWELLING [’|] We insure the house, the structures attached to it, ...

271 of 281 words are right (96.4%)
```

Step 2 has one new line:

```text
Stored  us-policies/us-home-2009.pdf: 6 pages, 9 chunks, read with OCR
```

| Step | Result |
|---|---|
| 3, dog | 2009 edition, scanned page 4, is first |
| 3, flood insurance | 2009 edition, scanned page 4, is first |
| 4 | The current policy, 7.1 ($1,000), is first. The 2009 edition, scanned page 4 ($500), is third |

## How good is OCR here?

| Measure | Result |
|---|---|
| Words read correctly | 97.1% of 1,674 |
| Amounts, percentages, codes and phone numbers | All 39 correct |
| Other numbers | One time limit is wrong. On page 4, "within 1 year" was read as "within \| year" |

Most mistakes are specks read as dots or commas. The last row matters more: the time limit simply disappeared, and nothing warned about it.

## Acceptance checks

| Check | How |
|---|---|
| The app recognises a scan by itself | Step 2 says "read with OCR" for one document only |
| A question finds text from the scan | Step 3 |
| Old and current amounts can be told apart | Step 4 |
| EU users don't see it | Ask the questions of step 3 with `--user eu` |
| No duplicates | Run `ingest` twice. The number of points stays the same |
| Tests pass | `dotnet test` ends with exit code 0 |

## Common questions

**Why not use OCR for every PDF?**
It is slower and makes mistakes. When a PDF already contains text, reading it directly is exact.

**Tesseract is 92% sure. Does that mean 92% of the words are right?**
No. It is Tesseract's own estimate. In our scan, more words were right than it thought, but it doesn't tell you which ones are wrong.

**Which policy is right about jewelry?**
Both, for different customers. Search can't know which policy applies. In Stage B, the assistant must say which edition an amount comes from, or ask.

**Why is the title stored in the chunk, but not in the embedding?**
We measured it. 8 questions were asked about the scan, and we counted how often it was in the top 5:

| Mode | No title | Title in text and embedding | Title in text only |
|---|---|---|---|
| Hybrid | 7 | 7 | **8** |
| Keyword | 7 | 6 | 6 |
| Semantic | 8 | 3 | 8 |

With the title in the embedding, all the chunks of the scan looked alike, and semantic search got much worse. Keyword search doesn't have this problem, and it needs the title to match "2009". 8 questions are few, so slice 6 measures this again with more.

**Why does the old policy appear for so many home questions?**
Its chunks cover several subjects each, because they are split by size. They match many questions a little. This is the price of losing the headings. Always read the title of a result.

**What about handwriting, stamps or tables in a scan?**
Tesseract isn't made for handwriting. Tables in a scan are read as plain text, with the problem shown in slice 4.
