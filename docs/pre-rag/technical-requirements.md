# Technical requirements: Stage A (Pre-RAG)

**Status:** agreed 2026-12-28

New to these terms? See the glossary in the [overview](specs/overview.md).

## Platform

| ID | Requirement |
|---|---|
| TR-01 | .NET 10 and C# 14 |
| TR-02 | A shared library, a console app and xUnit tests, so Stage B can reuse the library |
| TR-03 | Single-file demos in `samples`, at least one for each of slices 0 to 5 |
| TR-04 | Qdrant and the pipeline run as containers with Docker Compose |
| TR-05 | Settings come from `.env`, which is never committed |

## Sample documents

| ID | Requirement |
|---|---|
| TR-10 | 10 PDFs: simple, moderate and complex for each of the three categories, plus one scanned US policy |
| TR-11 | The section texts are kept in `data\content`. `gpt-5.4-mini` wrote those of the three simple documents, and Claude wrote those of the six documents with tables. A reset option writes them all again with `gpt-5.4-mini` |
| TR-12 | Table figures come from fixed data in each outline, so tests have known answers. Totals in the reports agree with the annual report |
| TR-13 | MigraDoc writes the PDFs, pinned to version 6.2.4 for its MIT licence |
| TR-14 | Realistic length: about 20 pages for each text PDF and 6 for the scanned one, about 175 pages in total |
| TR-15 | One fact sheet per policy goes into every LLM request, so sections don't contradict each other |
| TR-16 | The outline, the cached text, the PDFs and their JSON files are kept in Git |
| TR-17 | Amounts, percentages and codes in a text must exist in its fact sheet or tables. `generate` rejects a text with any other |
| TR-18 | The scanned policy was made once from `data\content\us-home-2009\original.txt`. `generate` doesn't create it |

Products covered by the policies:

| Level | US | EU |
|---|---|---|
| Simple | Home | Travel |
| Moderate | Auto | Home |
| Complex | Travel | Auto |
| Scanned | Home (older policy) | None |

## Parsing and chunking

| ID | Requirement |
|---|---|
| TR-20 | PdfPig reads text, Tabula extracts tables and Tesseract reads scanned PDFs. A PDF counts as scanned when it has images and no text. If only some pages have no text, `ingest` reports them as not read |
| TR-21 | Policy documents are split by heading. Sections over 400 words are split again between paragraphs |
| TR-22 | Tables in policies and reports get their own chunks. Each row is one line with its column names. Tables over two pages are joined, and long ones are split between rows |
| TR-23 | Scanned documents are split into pieces of 250 words, with 40 words of overlap. Each piece starts with the document's title, which is left out of the embedding |
| TR-24 | Tables need visible borders and at most two header rows |

## Storage and metadata

| ID | Requirement |
|---|---|
| TR-30 | One Qdrant server with three collections: `financial`, `us_policies`, `eu_policies` |
| TR-31 | Embeddings use `text-embedding-3-small` with 1536 dimensions |
| TR-32 | Category, region and roles come from the PDF's folder and access rules in configuration. PDFs in unknown folders are rejected |
| TR-33 | File hashes are stored in Qdrant to detect changes, so no second database is needed |
| TR-34 | A JSON file beside each PDF gives its title and product. It can never grant access |

Each chunk stores:

| Group | Fields |
|---|---|
| Source | `document_id`, `title`, `source_file`, `page`, `section` |
| Product | `product_type`, `product_code` (empty for documents without a product) |
| Access | `category`, `region`, `allowed_roles` |
| Version | `file_hash`, `version`, `is_active`, `ingested_at` |
| Chunk | `chunk_strategy`, `chunk_index`, `text` |

## Search

| ID | Requirement |
|---|---|
| TR-40 | Semantic search |
| TR-41 | Keyword search with BM25, using Qdrant's full-text index (Qdrant 1.20 or later). English word forms match, and common words are ignored |
| TR-42 | Hybrid search that pools the matches from all allowed collections, then merges the top 20 of both lists with Reciprocal Rank Fusion (`k` = 60). It is the default |
| TR-43 | The search library always applies `is_active = true` (from slice 1) and the access rules (from slice 3). Callers can't switch them off. Access is checked twice: which collections are searched, and every chunk |
| TR-44 | Optional product and category filters. They can only narrow the results, never widen them (slice 3) |
| TR-45 | Semantic matches that score below 0.25 are left out, also before a hybrid merge. Keyword search has no minimum score. Slice 6 checked the value with 35 questions |

## Pipeline

| ID | Requirement |
|---|---|
| TR-50 | Runs at the start, then on a cron schedule inside the app, by default at 02:00 UTC every day. A run that can't reach Azure or Qdrant is tried again after 1, 5 and 15 minutes |
| TR-51 | Processes only new or changed files. A new title, product or access rule counts as a change |
| TR-52 | Marks chunks of deleted files and old versions as inactive. If no PDFs are found at all, it changes nothing |
| TR-53 | Provides a manual command to purge inactive chunks |
| TR-54 | When a file fails, logs it, continues and reports it at the end. Its older version stays searchable |
| TR-55 | The container runs without administrator rights, reads `data` without being able to change it, and gets its settings when it starts |
| TR-56 | An `evaluate` command measures quality, speed and access with the questions in `data\evaluation` |

## Known risks

| Risk | When it is checked |
|---|---|
| Tabula may misread tables, and there is no fallback. Checked in slice 4 with two header rows and tables over two pages: every cell was right. Merged rows and tables without borders aren't supported | Slice 4, then with real documents |
| OCR can misread a figure without any warning. In the sample scan, one of the time limits was misread | With real documents |
| Old and current policies answer the same question differently. The title is the only label | Stage B |
| MigraDoc 6.2.4 gets no more free updates. One vulnerable dependency has already been replaced | Every slice, through NuGet's build warnings |
| BM25 scores from different collections are only roughly comparable, which affects executives. No fault was seen in slice 6, but only 6 of its questions were scored for the executive | With real documents |
| For a code typed on its own, such as `HO-120`, hybrid search can rank the right section below others. In slice 6 it was fourth, and keyword search had it first | Stage B |
| Inactive chunks influence BM25 scores slightly until they are purged. In slice 6, 2 of 30 result lists changed their order | Purge regularly |
| Hybrid search meets the quality target exactly, with no margin. It misses questions that use other words than the document | Stage B |
| Two runs at the same time, one by hand and one in the container, could store the same document twice | Before production |
