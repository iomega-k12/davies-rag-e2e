# Pre-RAG architecture

How the parts of Stage A work together. New to a term? See the glossary in the [overview](pre-rag/specs/overview.md#glossary).

## Overview

```mermaid
flowchart LR
    CREATE["generate"] --> WRITER["Document writer"]
    WRITER --> PDF["PDFs and<br/>JSON details"]
    WRITER <-->|missing texts| CHAT["Azure OpenAI<br/>gpt-5.4-mini"]

    STORE["ingest or<br/>schedule"] --> PIPE["Ingest pipeline"]
    PDF --> PIPE
    PIPE <-->|chunks to vectors| EMB["Azure OpenAI<br/>text-embedding-3-small"]
    PIPE --> DB[("Qdrant")]

    ASK["search"] --> FIND["Search service"]
    CHECK["evaluate"] --> EVAL["Evaluator"]
    EVAL -->|test questions| FIND
    FIND <-->|question to vector| EMB
    FIND <--> DB

    classDef cli fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
    classDef file fill:#fef3c7,stroke:#d97706,color:#78350f
    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef result fill:#f3f4f6,stroke:#4b5563,color:#111827

    class CREATE,STORE,ASK,CHECK cli
    class PDF file
    class WRITER,PIPE,FIND,EVAL core
    class CHAT,EMB azure
    class DB store
```

| Colour | Meaning |
|---|---|
| Blue | Commands of the console app, `Rag.Cli` |
| Green | Parts of the shared library, `Rag.Core` |
| Yellow | Files |
| Purple | Azure OpenAI |
| Red | Qdrant, which runs in Docker |
| Grey | What you get back |

## Storing documents

```mermaid
flowchart TB
    RUN["ingest, or schedule<br/>in a container"] --> PLAN
    PDF["PDFs and<br/>JSON details"] --> PLAN
    RULES["folders.json<br/>who may see each folder"] --> PLAN
    PLAN{"New or<br/>changed?"}

    PLAN -->|"yes: has text"| READ["Read text and tables<br/>PdfPig, Tabula"]
    PLAN -->|"yes: only images"| OCR["Read scanned pages<br/>Tesseract OCR"]
    READ --> HEAD["Split by heading,<br/>tables on their own"]
    OCR --> FIXED["Split by size,<br/>with overlap"]
    HEAD --> META["Add metadata<br/>access, version, page"]
    FIXED --> META
    META --> VEC["Create embeddings<br/>Azure OpenAI"]
    VEC -->|store new version| DB[("Qdrant<br/>us_policies, eu_policies,<br/>financial")]

    PLAN -.->|"hide old or deleted,<br/>show restored"| DB
    PURGE["purge"] -.->|delete hidden chunks| DB

    classDef cli fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
    classDef file fill:#fef3c7,stroke:#d97706,color:#78350f
    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef result fill:#f3f4f6,stroke:#4b5563,color:#111827

    class RUN,PURGE cli
    class PDF,RULES file
    class PLAN,READ,OCR,HEAD,FIXED,META core
    class VEC azure
    class DB store
```

- `ingest` and `schedule` use the same pipeline. Only new or changed PDFs are read, split and sent to Azure.
- Dotted arrows show, hide or delete chunks that are already stored.

## Searching

```mermaid
flowchart TB
    ASK["search<br/>question and user"] --> ACCESS
    USERS["users.json<br/>simulated users"] --> ACCESS
    RULES["folders.json<br/>who may see each folder"] --> ACCESS
    ACCESS["Access rules<br/>choose collections, build filter"]

    ACCESS --> VEC["Question to vector<br/>Azure OpenAI"]
    VEC --> SEM["Semantic search"]
    ACCESS --> KEY["Keyword search<br/>BM25"]
    SEM <-->|with the filter| DB[("Qdrant<br/>allowed collections only")]
    KEY <-->|with the filter| DB
    SEM --> RRF["Merge both lists<br/>RRF"]
    KEY --> RRF
    RRF --> TOP["Best 5 chunks<br/>title, page, section"]

    classDef cli fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
    classDef file fill:#fef3c7,stroke:#d97706,color:#78350f
    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef result fill:#f3f4f6,stroke:#4b5563,color:#111827

    class ASK cli
    class USERS,RULES file
    class ACCESS,SEM,KEY,RRF core
    class VEC azure
    class DB store
    class TOP result
```

- The access rules come before any search. They choose the collections a user may search, and Qdrant also checks every chunk.
- Hybrid search is the default and is shown here. With `--mode semantic` or `--mode keyword`, only that search runs and nothing is merged.

## Sequence

```mermaid
sequenceDiagram
    autonumber
    actor Op as Operator or schedule
    actor User as User (us, eu or exec)
    participant CLI as Rag.Cli
    participant Pipe as Ingest pipeline
    participant Search as Search service
    participant Files as PDFs and JSON files
    participant Azure as Azure OpenAI embeddings
    participant DB as Qdrant

    rect rgb(239, 246, 255)
        Note over Op, DB: Part 1: storing documents
        Op->>CLI: ingest, or the daily run
        CLI->>Pipe: Run
        Pipe->>Files: Find all PDFs

        break No PDFs found
            Pipe-->>CLI: Stop and change nothing
        end

        Pipe->>DB: Which versions are stored?
        DB-->>Pipe: File hashes, details, visible or hidden

        loop For each PDF
            Pipe->>Files: Read the PDF and its title and product
            Pipe->>Pipe: Compare with the stored versions

            alt Unchanged
                Note over Pipe: Nothing to do, no Azure call
            else A hidden version is back
                Pipe->>DB: Show that version, hide the others
            else New or changed
                alt The PDF has text
                    Pipe->>Pipe: Read text and tables, split by heading
                else Only images
                    Pipe->>Pipe: Read with OCR, split by size with overlap
                end
                Pipe->>Azure: Text of all chunks
                Azure-->>Pipe: One vector for each chunk
                Pipe->>DB: Store the new version with its metadata
                opt An older version exists
                    Pipe->>DB: Show the new version, hide the old one
                end
            else The PDF can't be read
                Note over Pipe: Report it, keep the old version, continue
            end
        end

        opt A stored PDF is gone
            Pipe->>DB: Hide its chunks
        end

        Pipe-->>CLI: Result for each PDF
        CLI-->>Op: Summary
    end

    rect rgb(240, 253, 244)
        Note over Op, DB: Part 2: searching (hybrid, the default)
        User->>CLI: search with a question
        CLI->>CLI: Look up the user's role and region
        CLI->>Search: User and question
        Search->>Search: Choose the allowed collections and build the filter

        Search->>Azure: The question
        Azure-->>Search: Question vector

        par In every allowed collection
            Search->>DB: Semantic search with the filter
        end
        DB-->>Search: Closest chunks, score 0.25 or higher

        par In every allowed collection
            Search->>DB: Keyword search (BM25) with the same filter
        end
        DB-->>Search: Chunks that share words with the question

        Search->>Search: Merge the top 20 of both lists (RRF)
        Search-->>CLI: Best 5 chunks

        alt Something was found
            CLI-->>User: Title, page, section and text
        else Nothing was found
            CLI-->>User: No relevant results
        end
    end
```

What to notice:

- **A document never disappears during an update.** The new version is stored before the old one is hidden.
- **Restricted text never reaches the app.** Qdrant applies the access filter during both searches, so nothing has to be removed afterwards.
- **"No relevant results" gives nothing away.** The message is the same whether the answer doesn't exist or the user may not see it.
- **Azure creates embeddings in two places only:** for the chunks of new or changed PDFs, and for the question in semantic or hybrid search.

Not shown: if Azure or Qdrant can't be reached, the whole run stops. The scheduled container then tries again after 1, 5 and 15 minutes.

## More detail

- [Technical requirements](pre-rag/technical-requirements.md)
- [Slice 3: access control](pre-rag/specs/slice-3-access-control.md)
- [Slice 6: versions, schedule and measuring](pre-rag/specs/slice-6-scheduled-container.md)
