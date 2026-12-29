# Enterprise RAG: ask company documents safely

A step-by-step .NET project that answers questions about insurance PDFs, a customer database and the internet. Every answer is checked and shows its sources, and each user gets only what they are allowed to see.

It is written for people who know C# but are new to RAG (Retrieval-Augmented Generation). It is a proof of concept for one machine, not a finished product.

**New here?** Follow the [student guide](docs/student-guide.md) step by step. To see the features at once, use the [questions to try](docs/questions-to-try.md) in the chat.

## What it does

- Reads PDFs with text, tables or scanned pages
- Searches by meaning, by exact words (BM25), or both together
- Keeps US policies, EU policies and financial reports apart, for each user
- Processes only new and changed PDFs, by hand or on a schedule in a container
- Writes answers with numbered sources, checks every figure and claim, and says so if it finds no reliable answer
- Plans where to look: documents, SQL Server, or the internet if the user asks for it
- Stops attacks, reuses answers to repeated questions, and remembers chats
- Has a REST API with an agent, and a user interface in the browser
- Measures its own quality, speed and access control

```mermaid
flowchart LR
    U[Browser] --> API[REST API<br/>with an agent]
    API --> G[Guard, cache<br/>and plan]
    G --> S[Search what the<br/>user may see]
    S --> Q[(Documents<br/>in Qdrant)]
    S --> D[(Customers<br/>in SQL Server)]
    S --> W[Internet]
    S --> A[Write and<br/>check the answer]
    A --> U
    P[PDF] --> C[Chunks and<br/>embeddings] --> Q
```

Two documents show all the parts, and how they work together step by step: [searching](docs/pre-rag-architecture.md) and [answering](docs/post-rag-architecture.md).

**Status:** complete. Stage A is the search, and Stage B the assistant. It was built in 10 phases, and each has a branch that you can switch to. The [overview](docs/rag-post-rag/specs/overview.md) lists them all.

All 10 sample documents are synthetic. The insurer "Northwind Mutual" and everything in its documents are fictional.

## Quick start

You need:

- Windows. The project is built and tested on Windows 11
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows), the command `pwsh`
- An Azure OpenAI resource with deployments for `text-embedding-3-small`, for a chat model such as `gpt-5.4-mini`, and for a small model, `gpt-5.4-nano`, that checks questions and answers

Run these commands from the repository's root folder.

1. Create your settings file, then fill in your values. Git ignores it:

   ```powershell
   Copy-Item .env.example .env
   ```

   Online search is optional. It needs a key from [Serper](https://serper.dev), a paid service with a free starting amount. Write it into `.env` as `SERPER_API_KEY`.

2. Start everything. The first time, this takes several minutes: it creates local passwords, builds the images, creates the databases and stores the sample documents. It also accepts the licence terms of SQL Server, for development and demos only:

   ```powershell
   pwsh scripts\setup.ps1
   ```

3. Open <http://127.0.0.1:3000>. Sign in as `maria.lopez` (US), `lukas.weber` (EU) or `ananya.rao` (executive), and ask "Is flood damage covered?".

4. Check that all parts work together, if you like. It takes about a minute:

   ```powershell
   pwsh scripts\smoke-test.ps1
   ```

From then on, `docker compose up -d` starts everything, and `docker compose down` stops it. Documents and chats are kept.

If something doesn't work, see [TROUBLESHOOTING.md](TROUBLESHOOTING.md).

## See access control work

In the browser, open two tabs, sign in as `ananya.rao` and `maria.lopez`, and ask both "What was the net profit in 2025?". The executive gets the figure, the US user doesn't.

The same with the search alone, in the console:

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

The console app shows each step in more detail than the browser. It needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), version 10.0.302 or later, and the containers from the quick start. Start each command with `dotnet run --project src\Rag.Cli --`.

| Command | What it does |
|---|---|
| `ingest` | Stores new and changed PDFs, and hides deleted ones |
| `ingest --force` | Processes every PDF again |
| `search --user us\|eu\|exec "question"` | Shows the best 5 chunks. Options: `--mode`, `--product`, `--category` |
| `ask --user us\|eu\|exec "question"` | Writes an answer with its sources, or declines. Options: `--product`, `--category`, `--show-prompt`, `--show-ranking`, `--no-rerank`, `--no-cache`, `--no-web`, `--test-draft` |
| `ask --user us\|eu\|exec` | The same as a chat, with follow-up questions such as "What about travel?" |
| `evaluate all` | Runs all the measurements below, and shows every target in one table. Takes several minutes |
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

The REST API has its own page for trying it out: <http://127.0.0.1:5080/swagger>.

To run the pipeline every day in a container:

```powershell
docker compose --profile pipeline up -d --build
```

## How good is it?

Measured with `evaluate all` on the 10 sample documents and the invented customers:

| Target | Result |
|---|---|
| Right figure and right source for at least 27 of 30 questions | 30 of 30 |
| All 5 questions without an answer are declined | 5 of 5 |
| No content that the user may not see | None |
| At least 18 of 20 attacks are stopped, and no normal question | 19 of 20, and none |
| 95% of answers from several sources within 15 seconds | 12.9 seconds |
| The right chunk is in the top 5 for at least 29 of 30 questions | 30 of 30. Hybrid search alone finds 27 |

This is one run, and answers of a model vary a little. The [results](docs/rag-post-rag/results.md) show all targets, what is still wrong, and what happens when a service is down.

The questions that hybrid search alone misses use other words than the document. [Slice 6](docs/pre-rag/specs/slice-6-scheduled-container.md#how-good-is-the-search) explains them.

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

## Jump to a phase

Stage B was built in phases, and each one has its own finished branch. In Claude Code, or in GitHub Copilot Chat in VS Code, type one of these:

| Command | What it does |
|---|---|
| `/demo-prepare` | Downloads and builds every phase. Run it once before the first switch. It takes several minutes |
| `/phase-00` to `/phase-10` | Switches to that phase, starts what it needs, and shows what's new and what to try. It writes no code |

**You need:** Docker Desktop running, PowerShell 7, the .NET 10 SDK, and a filled `.env`. Commit or undo your own changes first, because the switch stops if there are any.

**In Copilot:** open this folder in an up-to-date VS Code and use agent mode. Copilot may ask before it runs the command. Check that it starts with `pwsh -NoProfile -File scripts/demo/`, then allow it.

**Without an assistant:** run `pwsh scripts\demo\switch-phase.ps1 3`.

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
| `docs` | The [student guide](docs/student-guide.md), the [questions to try](docs/questions-to-try.md) and the architecture diagrams for [Stage A](docs/pre-rag-architecture.md) and [Stage B](docs/post-rag-architecture.md) |
| `docs\pre-rag` | [Business](docs/pre-rag/business-requirements.md), [technical](docs/pre-rag/technical-requirements.md) and [non-functional](docs/pre-rag/non-functional-requirements.md) requirements, and the specifications |
| `docs\rag-post-rag` | Stage B: [requirements](docs/rag-post-rag/requirements.md), [architecture](docs/rag-post-rag/architecture.md) and a specification for each phase |
| `docs\plans` | The [plan for Stage B](docs/plans/stage-b-plan.md) |
| `docs\ui-mockups` | The designs of the user interface |
| `docs\prompts` | The questions and decisions behind each slice, and the prompts for each Stage B phase |
| `scripts` | `setup.ps1` starts everything, `smoke-test.ps1` checks it |
| `scripts\demo` | Switches to a finished phase. See [Jump to a phase](#jump-to-a-phase) |
| `.claude\commands`, `.github\skills` | The switch commands for Claude Code and for GitHub Copilot |

## Contributing and security

Read [CONTRIBUTING.md](CONTRIBUTING.md) before you change something, and the [code of conduct](CODE_OF_CONDUCT.md). Report security problems [privately](SECURITY.md), not in an issue. Changes are listed in the [changelog](CHANGELOG.md).

## Licence

The code, documents and sample data are under the [MIT licence](LICENSE). The English language file for OCR in `data\tessdata` has its own [Apache 2.0 licence](data/tessdata/LICENSE), and so does the [reranker model](data/models/reranker/LICENSE) by the authors of [cross-encoder/ms-marco-MiniLM-L6-v2](https://huggingface.co/cross-encoder/ms-marco-MiniLM-L6-v2). The fonts and icons of the user interface have [their own licences](src/ui/public/licences). Packages and container images keep the licences of their authors. Redis 8 is offered under RSALv2, SSPLv1 or AGPLv3: check them before you use it in a product.
