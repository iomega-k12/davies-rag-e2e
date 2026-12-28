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
| TR-11 | `gpt-5.4-mini` writes the text. It is cached in `data\content`, and a reset option creates it again |
| TR-12 | Table figures come from fixed data, so tests have known answers |
| TR-13 | MigraDoc writes the PDFs, pinned to version 6.2.4 for its MIT licence |
| TR-14 | Realistic length: about 20 pages for each text PDF and 6 for the scanned one, about 186 pages in total |
| TR-15 | One fact sheet per policy goes into every LLM request, so sections don't contradict each other |
| TR-16 | The outline, the cached text, the PDFs and their JSON files are kept in Git |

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
| TR-20 | PdfPig reads text, Tabula extracts tables and Tesseract reads scanned pages |
| TR-21 | Policy documents are split by heading. Sections over 400 words are split again between paragraphs |
| TR-22 | Financial reports, and tables inside policies, use table-aware chunking |
| TR-23 | Scanned documents are split by fixed size with overlap |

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
| TR-45 | Semantic matches that score below 0.25 are left out, also before a hybrid merge. Keyword search has no minimum score. The value is checked in slice 6 |

## Pipeline

| ID | Requirement |
|---|---|
| TR-50 | Runs on a cron schedule inside the app, daily by default |
| TR-51 | Processes only new or changed files |
| TR-52 | Marks chunks of deleted files and old versions as inactive |
| TR-53 | Provides a manual command to purge inactive chunks |
| TR-54 | When a file fails, logs it, continues and reports it at the end |

## Known risks

| Risk | When it is checked |
|---|---|
| Tabula may misread merged cells, and there is no fallback | Slice 4 |
| Tesseract may need extra native libraries in a Linux container | Slices 5 and 6 |
| MigraDoc 6.2.4 gets no more free updates. One vulnerable dependency has already been replaced | Every slice, through NuGet's build warnings |
| BM25 scores from different collections are only roughly comparable, which affects executives | Slice 6 |
| For a code typed on its own, such as `HO-120`, hybrid search can rank the right section below others | Slice 6 |
| Inactive chunks may still influence BM25 scores until they are purged | Slice 6 |
