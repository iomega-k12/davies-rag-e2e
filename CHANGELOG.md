# Changelog

The project has no numbered releases yet. Each entry is one slice, newest first.

## Unreleased

### Added
- [Architecture of Stage B](docs/post-rag-architecture.md), with component and sequence diagrams
- A step-by-step [student guide](docs/student-guide.md), and [questions to try](docs/questions-to-try.md) in the chat for every feature
- The commands `/phase-00` to `/phase-10` and `/demo-prepare` for GitHub Copilot in VS Code, on every branch
- Phase 10: `scripts\setup.ps1` starts the whole system on a computer that has only Docker. After that, `docker compose up -d` is enough
- The databases and the first documents are stored by two jobs that run once. Each service waits until the ones it needs are ready, and has a memory limit
- `scripts\smoke-test.ps1` checks the running system, and `evaluate all` shows every target in one table
- Phase 9: a user interface in the browser, with React. It shows live steps, sources that open to their text, and cards for customers, claims and weather
- Light and dark, layouts for desktop, tablet and phone, and a container with nginx that also forwards requests to the API
- Phase 8: a REST API with an agent (Microsoft Agent Framework). Replies come as JSON or as a stream, and chats are saved in SQL Server
- Tools for weather and local time in five cities, and for the user's own preferences. Their results are cited and checked like documents
- Brief or detailed answers, as the user prefers
- Health checks, an OpenAPI description with a Swagger page, and a container for the API
- Phase 7: one question can use documents, the customer database and the internet. If something is missing, it is searched again, at most 3 rounds in total
- Online search with Serper, only if the user asks for it and without private details. `--no-web` switches it off
- If a source is down, the others still answer, and the answer names the gap
- `evaluate federation`
- Phase 6: executives can ask about customers, policies and claims in SQL Server, with seven fixed functions or generated SQL that is checked and shown
- `scripts\database\initialize.ps1`, `evaluate sql`, and a read-only login that can't see dates of birth
- Phase 5: a semantic cache in Redis. A repeated question is answered in 0.1 seconds, and one in other words in about 3
- Answers are kept apart by access group, and become unusable when a document changes
- `evaluate cache`, the `cache` command and `--no-cache`
- Phase 4: guards that stop attacks, unrelated questions and private data, first with rules and then with a small model
- A check of every figure and claim against the cited sources. A wrong answer is written once more, then declined with the closest sources
- `evaluate guardrails`, and `--test-draft` to try a wrong answer
- Phase 3: a reranker that runs on this computer, with `--show-ranking` and `--no-rerank`
- A limit of 3,000 tokens for the sources. Important text over it is shortened to whole sentences
- A summary for long chats, and `evaluate ranking`
- Phase 2: `ask` without a question starts a chat, and follow-up questions are understood
- A planner that adds searches in insurance language, and searches only where the answer can be
- `evaluate routing`, with 34 questions
- Phase 1: `ask` writes an answer with its sources, or declines. `--show-prompt` shows the complete prompt
- Answers for both editions of the US home policy, with the values of the old edition checked in code
- `evaluate answers`, and a sample that compares answers with and without documents
- Stage B: requirements, architecture, and a specification and prompt for each of the 10 phases
- Slash commands and scripts that switch to a finished phase for a demo
- Mockups for the user interface
- README, MIT licence, contribution guide, code of conduct, security policy and troubleshooting guide

## Slice 6: Scheduled container (2026-12-28)

### Added
- Versions: only new and changed PDFs are processed. Old and deleted ones are hidden, and can be restored
- `purge`, `schedule` and `evaluate` commands, and `ingest --force`
- A container that runs the pipeline every day
- 35 test questions in `data\evaluation`

### Changed
- `ingest` now reports each PDF as added, updated, restored, unchanged, hidden or failed

## Slice 5: Scanned PDF (2026-12-28)

### Added
- OCR for scanned PDFs, with Tesseract
- A scanned home policy from 2009
- A warning for pages that contain only an image

## Slice 4: Tables (2026-12-28)

### Added
- Table chunks that keep each figure with its row and column names, also for tables over two pages
- Six longer documents with tables
- A check that rejects invented figures in generated texts

## Slice 3: Access control and metadata filtering (2026-12-28)

### Added
- Simulated users, and access rules that are checked twice
- EU and financial documents
- Filters by product and category

### Changed
- `search` requires `--user`

## Slice 2: Keyword and hybrid search (2026-12-28)

### Added
- Keyword search with BM25
- Hybrid search, which is now the default

## Slice 1: First end-to-end path (2026-12-28)

### Added
- The library and the console app, with `generate`, `ingest` and `search`
- Splitting by heading, and 17 metadata fields for each chunk

## Slice 0: Foundation (2026-12-28)

### Added
- Qdrant with Docker Compose
- A one-file demo of the whole workflow
