# Enterprise RAG: search company documents safely

A step-by-step .NET project that turns insurance PDFs into content you can search with a question in plain English. Each user finds only what they are allowed to see.

It is written for people who know C# but are new to RAG (Retrieval-Augmented Generation). It is a proof of concept for one machine, not a finished product.

## What it does

- Reads PDFs with text, tables or scanned pages
- Searches by meaning, by exact words (BM25), or both together
- Keeps US policies, EU policies and financial reports apart, for each user
- Processes only new and changed PDFs, by hand or on a schedule in a container
- Measures its own search quality, speed and access control

```mermaid
flowchart LR
    A[PDF] --> B[Read text, tables<br/>or scanned pages]
    B --> C[Split into chunks]
    C --> D[Create embeddings]
    D --> E[(Qdrant)]
    Q[Question and user] --> G[Search what<br/>the user may see]
    E --> G
    G --> H[Best 5 chunks]
```

The [architecture](docs/pre-rag-architecture.md) shows all the parts, and how they work together step by step.

**Status:** Stage A, the search, is complete. Stage B, an assistant that writes checked answers from the results, is being built in 10 phases. Phases 1 to 9 are ready to try: written answers with sources, follow-up questions, a reranker, checks for attacks and mistakes, a cache for repeated questions, answers from a customer database, online search on request, a REST API with saved chats, and a user interface in the browser. The [overview](docs/rag-post-rag/specs/overview.md) lists them all.

All 10 sample documents are synthetic. The insurer "Northwind Mutual" and everything in its documents are fictional.

## Quick start

You need:

- Windows. The project is built and tested on Windows 11
- The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), version 10.0.302 or later
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- An Azure OpenAI resource with deployments for `text-embedding-3-small`, and a chat model such as `gpt-5.4-mini`. `ask` also needs a small model, `gpt-5.4-nano`, that checks questions and answers

Run these commands from the repository's root folder.

1. Create your settings file, then fill in your values. Git ignores it:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Start Qdrant, the vector database, and Redis, the cache:

   ```powershell
   docker compose up -d qdrant redis
   ```

   For questions about customers, also create the database once. This starts SQL Server and accepts its licence terms, for development and demos only:

   ```powershell
   pwsh scripts\database\initialize.ps1
   ```

   Online search is optional. It needs a key from [Serper](https://serper.dev), a paid service with a free starting amount. Write it into `.env` as `SERPER_API_KEY`.

3. Store the sample documents. This calls Azure and takes about 30 seconds:

   ```powershell
   dotnet run --project src\Rag.Cli -- ingest
   ```

4. Ask a question:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us "Is flood damage covered?"
   dotnet run --project src\Rag.Cli -- ask --user us "Is flood damage covered?"
   ```

If something doesn't work, see [TROUBLESHOOTING.md](TROUBLESHOOTING.md).

## See access control work

Ask the same question as two different users:

```powershell
dotnet run --project src\Rag.Cli -- search --user exec "What was the net profit in 2025?"
dotnet run --project src\Rag.Cli -- search --user us "What was the net profit in 2025?"
```

The executive finds the annual report. The US business user never does.

| User | Financial reports | US policies | EU policies |
|---|---|---|---|
| `us` | No | Yes | No |
| `eu` | No | No | Yes |
| `exec` | Yes | Yes | Yes |

The users are simulated. There is no sign-in, so don't use this project with real documents as it is.

## Commands

Start each one with `dotnet run --project src\Rag.Cli --`.

| Command | What it does |
|---|---|
| `ingest` | Stores new and changed PDFs, and hides deleted ones |
| `ingest --force` | Processes every PDF again |
| `search --user us\|eu\|exec "question"` | Shows the best 5 chunks. Options: `--mode`, `--product`, `--category` |
| `ask --user us\|eu\|exec "question"` | Writes an answer with its sources, or declines. Options: `--product`, `--category`, `--show-prompt`, `--show-ranking`, `--no-rerank`, `--no-cache`, `--no-web`, `--test-draft` |
| `ask --user us\|eu\|exec` | The same as a chat, with follow-up questions such as "What about travel?" |
| `evaluate` | Measures quality, speed and access with 35 test questions |
| `evaluate answers` | Measures the written answers with the same questions |
| `evaluate routing` | Measures how questions are understood and where they are searched |
| `evaluate ranking` | Measures the order of the results before and after reranking |
| `evaluate guardrails` | Measures what the guards stop, and what they let through |
| `evaluate cache` | Measures which questions the cache treats as equal |
| `evaluate sql` | Measures the answers from the customer database, and tries to change it |
| `evaluate federation` | Measures answers from several sources, and what would be sent online. Uses 3 paid online searches |
| `cache` | Counts the stored answers. `cache --clear` deletes them |
| `purge` | Counts the hidden chunks. `purge --yes` deletes them for good |
| `schedule` | Runs `ingest` now and then every day, until you stop it |
| `generate` | Writes the sample documents. Finished ones are reused |

To use the assistant in the browser, start it and open <http://127.0.0.1:3000>. Sign in as `maria.lopez` (US), `lukas.weber` (EU) or `ananya.rao` (executive):

```powershell
pwsh scripts\database\initialize.ps1
docker compose up -d --build ui
```

This also starts the REST API. Its own page is <http://127.0.0.1:5080/swagger>.

To run the pipeline every day in a container:

```powershell
docker compose --profile pipeline up -d --build
```

## How good is it?

Measured with `evaluate` on the 10 sample documents:

| Target | Result |
|---|---|
| The right chunk is in the top 5 for at least 90% of 30 questions | 27 of 30, exactly 90% |
| 95% of searches finish within 2 seconds | 0.35 seconds |
| No restricted results | None among 1,326 results |

With the planner and reranker of Stage B, the right chunk is in the top 5 for all 30 questions. `evaluate answers` found 29 and 30 right answers of 30 in the last two runs, and all 5 questions without an answer were declined. `evaluate guardrails` stopped 19 and 20 of 20 attacks, and none of the 30 normal questions. `evaluate cache` found 20 of 20 questions in other words, and made no wrong match among 20 nearly equal ones. The specifications of [phase 4](docs/rag-post-rag/specs/phase-04-guardrails.md) and [phase 5](docs/rag-post-rag/specs/phase-05-semantic-cache.md) list what is still wrong.

The questions that search misses use other words than the document. [Slice 6](docs/pre-rag/specs/slice-6-scheduled-container.md#how-good-is-the-search) explains them.

## Learn it step by step

The project was built in slices. Each one adds a feature, explains the choices behind it, and ends with something you can run. Start with the [overview](docs/pre-rag/specs/overview.md), which also has a glossary.

| Slice | You learn | Sample to run |
|---|---|---|
| [0: Foundation](docs/pre-rag/specs/slice-0-foundation.md) | Chunks, embeddings and vectors | `samples\00-mini-rag.cs` |
| [1: First end-to-end path](docs/pre-rag/specs/slice-1-first-path.md) | Splitting by heading | `samples\01-chunking.cs` |
| [2: Keyword and hybrid search](docs/pre-rag/specs/slice-2-hybrid-search.md) | BM25 and merging result lists | `samples\02-hybrid-search.cs` |
| [3: Access control](docs/pre-rag/specs/slice-3-access-control.md) | Filtering safely | `samples\03-access-control.cs` |
| [4: Tables](docs/pre-rag/specs/slice-4-tables.md) | Keeping rows and columns together | `samples\04-tables.cs` |
| [5: Scanned PDF](docs/pre-rag/specs/slice-5-scanned-pdf.md) | OCR and its mistakes | `samples\05-ocr.cs` |
| [6: Scheduled container](docs/pre-rag/specs/slice-6-scheduled-container.md) | Processing only changes, and measuring search | The commands above |

Run a sample with `dotnet run samples\00-mini-rag.cs`.

## Where things are

| Folder | Contents |
|---|---|
| `src\Rag.Core` | The library: reading, splitting, storing, searching and answering, and the access rules |
| `src\Rag.Cli` | The console app and the simulated users |
| `src\api` | The REST API: agent, chats, preferences and health checks |
| `src\ui` | The user interface: React, Vite and JavaScript |
| `tests` | Tests for the library and for the API. They need neither Azure nor Docker. Those of the user interface are in `src\ui\tests` |
| `samples` | One single-file demo for each of slices 0 to 5, `06-grounded-answer.cs` for phase 1, `07-query-planning.cs` for phase 2, `08-reranking.cs` for phase 3, `09-guardrails.cs` for phase 4, `10-semantic-cache.cs` for phase 5, `11-sql-rag.cs` for phase 6 and `12-agentic-loop.cs` for phase 7 |
| `data` | The PDFs, their texts, the test questions and the OCR language file |
| `docs` | The [architecture diagrams](docs/pre-rag-architecture.md) |
| `docs\pre-rag` | [Business](docs/pre-rag/business-requirements.md), [technical](docs/pre-rag/technical-requirements.md) and [non-functional](docs/pre-rag/non-functional-requirements.md) requirements, and the specifications |
| `docs\rag-post-rag` | Stage B: [requirements](docs/rag-post-rag/requirements.md), [architecture](docs/rag-post-rag/architecture.md) and a specification for each phase |
| `docs\plans` | The [plan for Stage B](docs/plans/stage-b-plan.md) |
| `docs\ui-mockups` | The designs for the Stage B user interface |
| `docs\prompts` | The questions and decisions behind each slice, and the prompts for each Stage B phase |
| `scripts\demo` | Switches to a finished phase for a demo. In Claude Code: `/phase-00` to `/phase-10` |

## Contributing and security

Read [CONTRIBUTING.md](CONTRIBUTING.md) before you change something, and the [code of conduct](CODE_OF_CONDUCT.md). Report security problems [privately](SECURITY.md), not in an issue. Changes are listed in the [changelog](CHANGELOG.md).

## Licence

The code, documents and sample data are under the [MIT licence](LICENSE). The English language file for OCR in `data\tessdata` has its own [Apache 2.0 licence](data/tessdata/LICENSE), and so does the [reranker model](data/models/reranker/LICENSE) by the authors of [cross-encoder/ms-marco-MiniLM-L6-v2](https://huggingface.co/cross-encoder/ms-marco-MiniLM-L6-v2). The fonts and icons of the user interface have [their own licences](src/ui/public/licences). Packages and container images keep the licences of their authors. Redis 8 is offered under RSALv2, SSPLv1 or AGPLv3: check them before you use it in a product.
