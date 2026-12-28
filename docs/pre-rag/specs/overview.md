# Implementation specification: overview

For students who know C# but are new to RAG (Retrieval-Augmented Generation).

## The idea

A language model doesn't know your company's documents. RAG fixes that by first *finding* the relevant text, then giving it to the model to write an answer. This project builds the finding part first. That is Stage A, or Pre-RAG.

## The workflow

```mermaid
flowchart LR
    A[PDF] --> B[Read text]
    B --> C[Split into chunks]
    C --> D[Create embeddings]
    D --> E[(Qdrant)]
    Q[Question] --> F[Create embedding]
    F --> G[Search]
    E --> G
    G --> H[Closest chunks]
```

Every slice improves one or more of these steps. The shape stays the same.

## Slices

| Slice | What it adds | Status |
|---|---|---|
| [0: Foundation](slice-0-foundation.md) | Repository, Qdrant and a mini demo of the whole workflow | Built |
| [1: First end-to-end path](slice-1-first-path.md) | The proper version for one US policy | Built |
| [2: Keyword and hybrid search](slice-2-hybrid-search.md) | Search by exact words, and both methods together | Built |
| [3: Categories and access control](slice-3-access-control.md) | EU and financial documents, who can see what, and filtering by product or category | Built |
| [4: Tables](slice-4-tables.md) | Finding figures inside tables, and six more documents | Built |
| [5: Scanned PDF](slice-5-scanned-pdf.md) | Reading text from images | Built |
| [6: Scheduled container](slice-6-scheduled-container.md) | Processing only what changed, on a schedule, and measuring the search | Built |

## Glossary

| Term | Meaning |
|---|---|
| Chunk | A short piece of a document. Search returns chunks, not whole documents |
| Overlap | Words repeated at the start of the next chunk, so text cut at a boundary keeps some context |
| Embedding | A list of numbers that represents the meaning of a text. Similar meanings give similar numbers |
| Vector | Another name for that list of numbers |
| Vector database | A database that finds the vectors closest to a given one. Here, Qdrant |
| Collection | A named group of vectors in Qdrant, similar to a table |
| Point | One entry in a collection: an ID, a vector and a payload |
| Payload | The data stored with a vector, such as the chunk's text and page number |
| Metadata | Facts about a chunk, such as its page, product and who may see it. Stored in the payload |
| Access control | Making sure each user finds only what they may see |
| Fact sheet | The fixed amounts and time limits every section of a sample policy must agree with |
| Cosine similarity | A score for how close two vectors are. Higher means closer in meaning |
| Semantic search | Finding text by meaning |
| BM25 | A standard way to rank text by matching words. Rare words count more |
| Keyword search | Finding text that shares words with the question. Ranked here with BM25 |
| Hybrid search | Combining semantic and keyword results |
| Reciprocal Rank Fusion (RRF) | Merging result lists by position instead of score |
| Table-aware chunking | Storing each table row together with its column names |
| OCR | Optical character recognition: reading text from an image |
| File hash | A short code calculated from a file. If the file changes, so does the code |
| Hidden chunk | A chunk with `is_active = false`. It is still stored, but search never returns it |
| Purge | Deleting the hidden chunks for good |
| Cron schedule | Five values that say when something runs. `0 2 * * *` means 02:00 every day |

## More detail

- [Business requirements](../business-requirements.md)
- [Technical requirements](../technical-requirements.md)
- [Non-functional requirements](../non-functional-requirements.md)
- [Questions and decisions](../../prompts/001-stage-a-planning.md)
