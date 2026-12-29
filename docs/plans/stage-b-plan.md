# Stage B plan: agentic RAG, REST API and UI

## Context

Stage A stores and searches documents safely, but only returns chunks. Stage B turns them into checked answers with sources, through an agentic RAG pipeline, a REST API and a React UI.

It is also teaching material. Each phase is built once and committed to its own branch. During a demo, a slash command only switches to a finished branch, so nobody waits for code to be written.

**Status (29 December 2026):** phase 0 is written. No Stage B code exists yet.

**To continue:** use the build prompt in [009-phase-01-grounded-answer.md](../prompts/009-phase-01-grounded-answer.md). Every phase ends with a review stop. The details are in the [specifications](../rag-post-rag/specs/overview.md). If they differ from this plan, the specifications are right.

**Check again before each phase:** package and image versions, and the [Azure model retirement dates](https://learn.microsoft.com/en-us/azure/foundry/openai/concepts/model-retirement-schedule), because they change.

## Decisions

| Topic | Decision |
|---|---|
| Versions | .NET 10 and C# 14. C# 15 belongs to .NET 11 |
| Vector routing | The three Qdrant collections in one server, plus SQL Server and online search |
| Demo jump | One slash command per phase, stored in `.claude\commands` |
| Sign-in | Fixed demo users in SQL Server, no password. Unknown IDs are refused |
| Guardrails | Code rules first, then `gpt-5.4-nano`. `gpt-4.1-mini` retires on 14 April 2027 |
| Answers | `gpt-5.4-mini` |
| Reranking | Local cross-encoder model on ONNX Runtime |
| SQL data | Executives only. Fixed functions first, generated SQL if none fits |
| Online search | Serper, for public information only, with private details removed first |
| Failed hallucination check | Write the answer once more, then decline and show the closest sources |
| Streaming | Progress streams live. The answer streams only after it passes the checks |
| UI | All mockup screens, including weather and all eight preferences, plus sources and step labels. Customer cards show the insurance customers |
| Phases | 10, RAG first |
| Specifications | All 10 written in full in phase 0, then updated to match the code after each phase |
| Prompts | One file per phase in `docs\prompts`, all written in phase 0, each with a demo prompt and a build prompt |

## Architecture

```mermaid
flowchart LR
    UI[React UI] --> API[REST API]
    API --> Chat[ChatService] --> Agent[MAF agent]
    Agent --> Ctx[RAG context provider]
    Agent --> Tools[Weather, time, preference tools]
    Ctx --> Pipe[Rag.Core answer pipeline]
    Pipe --> Q[(Qdrant: US, EU, financial)]
    Pipe --> S[(SQL Server: insurance)]
    Pipe --> W[Serper]
    Pipe --> R[(Redis: cache)]
    Chat --> C[(SQL Server: users, chats)]
```

### Order of steps for one question

1. **Input guard:** rules, then the small model. A blocked question goes no further.
2. **Rewrite:** makes a follow-up question complete, using recent chat turns.
3. **Cache lookup:** a first question is looked up without rewriting. A match returns the stored answer and its sources.
4. **Plan and route:** picks collections, SQL and online search, only from what the user may use. It can set product and category filters.
5. **Federated search:** all chosen sources run at the same time. One failed source doesn't stop the others, and the answer says it was missing.
6. **Rerank,** then **check whether the results are enough.** If not, search again with a better question, at most 3 rounds. This loop makes it agentic.
7. **Fit the context:** remove duplicates, keep whole chunks within a token limit, and compress only when over it. Figures and sources must survive.
8. **Augment and generate:** the prompt template holds the rules, numbered sources and the question.
9. **Hallucination check:** every claim needs a source, and every figure must appear in it.
10. **Output guard,** then **store in the cache.**

The pipeline has two halves, `PrepareAsync` (steps 1 to 7) and `CheckAsync` (9 and 10). The command line and the API use the same halves; only step 8 differs, because in the API the agent writes the answer. No RAG logic is written twice.

### Rules that hold in every phase

- Access is decided in code by `AccessRules`, never by a model. The model can only narrow it.
- Text from documents, websites and SQL is data. It is marked as such in the prompt, and instructions in it are ignored.
- The two US home policies (2009 and current) can differ. The answer names the edition or asks which one applies.
- Logs hold step names, times, counts and outcomes. They never hold questions, customer data or keys.

### Semantic cache

| Rule | Reason |
|---|---|
| Key includes access group, filters, answer style, language, prompt version and document version | An executive answer can't reach a US user, and new documents make old answers unusable |
| Only checked answers based on documents are stored | SQL and online results change, and customer data shouldn't be copied |
| Numbers, dates and codes in both questions must be equal | "HO-100" and "HO-120" are close in meaning but not the same |
| Similarity only finds candidates. `gpt-5.4-mini` confirms that both questions ask the same. Entries expire after 24 hours | Measured in phase 5: no similarity limit separates right from wrong matches |
| If Redis is down, the question is answered without it | The cache is only for speed |

## Phases

Each branch contains all the earlier ones. Phases 1 to 7 add options to a new `ask` command, which prints every step.

| # | Branch | Built | Try it |
|---|---|---|---|
| 0 | `master` | Specification, commands, switch script | `/phase-00` |
| 1 | `phase-01-grounded-answer` | Prompt template, augmentation, generation, sources, retries and time limits | A US question with sources. A question without an answer is declined |
| 2 | `phase-02-rewrite-route` | Rewriting, routing, automatic filters | "What about travel?" as a follow-up. See which collections were chosen |
| 3 | `phase-03-rerank-context` | Local reranker, token limit, compression | Order before and after. A long question that needs compression |
| 4 | `phase-04-guardrails` | Input and output guards, hallucination check, one retry | A prompt attack, an off-topic question, a deliberately wrong draft |
| 5 | `phase-05-semantic-cache` | Redis and the cache rules above | The same question in other words. US and executive users side by side |
| 6 | `phase-06-sql-rag` | SQL Server, functions, generated SQL | "Which claims are in review?" as executive, then as US |
| 7 | `phase-07-agentic-federation` | Online search, federation, repeated search | One question that needs a policy, claims data and a public source |
| 8 | `phase-08-rest-api` | Agent, both message endpoints, sessions, health, OpenAPI, API image | `curl -N` shows progress, then the answer. Restart and continue a chat |
| 9 | `phase-09-react-ui` | All screens, sources, cards, light and dark, UI image | The full flow in a browser |
| 10 | `phase-10-full-stack` | One Compose file, final evaluation, all documents | `docker compose up` starts everything |

A fix to an earlier phase is merged forward into every later branch, and the tests run again on each.

## Demo switching

`/phase-03` runs `scripts\demo\switch-phase.ps1 3`, which:

1. Stops if there are uncommitted changes. It never discards or stashes them.
2. Switches to the branch.
3. Builds, and starts the containers that phase needs from images made earlier.
4. Checks that each service is ready.
5. Prints `docs\rag-post-rag\demo\phase-03.md` from that branch: what's new, files to open, commands to try.

- The command files tell the assistant to run only this script and never write code. They are committed before phase 1, so they are the same on every branch.
- `/demo-prepare` builds and tags all images beforehand, for example `enterprise-rag-api:phase-08`. Run it the day before.
- Data stays in Docker volumes. Database changes only add things, so moving back to an earlier phase works.
- Target: a switch takes under 30 seconds on this computer. I'll measure it.

## Prompt files

Each phase has one file in `docs\prompts`, from `009-phase-01-grounded-answer.md` to `018-phase-10-full-stack.md`. The names match the branches.

| Part | Contents |
|---|---|
| Demo prompt | Says the phase is already built, runs the switch script and never writes code. Same as the slash command, and also works in GitHub Copilot |
| Build prompt | The request that creates the phase: spec to read, scope, rules, checks, and stop for review. I follow it when building |
| Questions and decisions | Empty at first, filled in while building |

The demo prompt comes first and the build prompt carries a clear "this starts a real build" note, so the wrong one isn't pasted during a demo.

## Code structure

| Path | Contents |
|---|---|
| `src\Rag.Core\` | New folders: `Answering`, `Prompts`, `Routing`, `Reranking`, `Context`, `Guardrails`, `Caching`, `Federation`, `WebSearch`, `StructuredData`. One class per file, as in Stage A |
| `src\api\Rag.Api\` | `Program.cs`, `Endpoints\`, `Agent\` (factory, context provider, tools), `Chats\`, `Health\`, `Dockerfile` |
| `src\ui\` | React, Vite, JavaScript, CSS modules: `api\`, `components\`, `screens\`, `styles\tokens.css`, nginx, `Dockerfile` |
| `scripts\database\` | Schema, seed data and logins, adapted from your SQL sample |
| `scripts\demo\` | Phase switching and preparation |
| `tests\Rag.Tests\`, `tests\Rag.Api.Tests\` | Tests with fake models. They never call Azure, Serper or Open-Meteo |
| `.claude\commands\` | The phase commands (new top-level folder, approved) |

**Reused:** `SearchService`, `AccessRules`, `UserAccess`, `RankFusion`, `Settings`, `Embedder`, `FigureChecker`, `Evaluator`, `ErrorMessages` and `JsonLog` in `src`. From your SQL sample: the tools, `SqlGuard`, `SqlQueryTool` and the scripts. Model calls go through `IChatClient`, which the agent framework needs too.

**New packages, versions checked when each phase starts:** Microsoft Agent Framework 1.29.0, EF Core 10 for SQL Server, SQL ScriptDom, NRedisStack, ONNX Runtime, ML Tokenizers, HTTP resilience, ASP.NET Core OpenAPI.

**Containers:** Qdrant v1.21.0, official Redis 8 image (8.12.2 was the newest I found), and the SQL Server 2025 image already on this computer. All versions are pinned, not `latest`, so a demo can't change overnight. All ports are open to this computer only.

## API

| Method and path | Purpose |
|---|---|
| `POST /api/sign-in` | Known user ID returns the user and preferences, otherwise 404 |
| `GET`, `PUT /api/users/{userId}/preferences` | The eight mockup preferences |
| `GET /api/users/{userId}/chats` and `/{chatId}` | Chat list, and one chat with sources and cards |
| `POST .../chats/{chatId}/messages` | Whole reply as JSON |
| `POST .../chats/{chatId}/messages/stream` | Server-sent events: `step`, `tool`, `text`, `sources`, `done`, `error` |
| `GET /health/live`, `/health/ready`, `/openapi/v1.json` | Running, dependencies reachable, API description |

- Both message endpoints use the same `ChatService`. JSON just collects the events.
- Another user's chat returns 404. A second message during a reply returns 409.
- Chats live in their own `AssistantDb` database. The read-only login for generated SQL can't reach it.
- Ready fails if SQL Server or Qdrant is down. Redis being down is reported but doesn't fail it.
- **Limit to state clearly:** with no password, anyone who can open the app can act as any user. Demo use only.

**Demo users:** `maria.lopez` (US), `lukas.weber` (EU), `ananya.rao` (executive, as in the mockups).

## UI

- Colours, type, spacing and motion come from the mockups' design system. Fonts and icons are bundled, so nothing loads from Google.
- The sign-in text changes, because unknown IDs no longer create a profile. The SSO button and "Preview server-offline state" stay as inactive mockup items.
- Added: numbered sources with title, page and section, labels for online sources, live step labels, and a "from cache" label.
- Weather uses Open-Meteo, which needs no key. It covers the mockups' five cities. Weather and preferences are agent tools, separate from RAG.
- Checked at 1440, 768 and 390 pixels, in light and dark, and by keyboard.

## Settings you need to add

| Setting | Before phase |
|---|---|
| `AZURE_OPENAI_GUARD_DEPLOYMENT`, after creating a `gpt-5.4-nano` deployment | 4 |
| `SERPER_API_KEY`. **It isn't in `.env` today** | 7 |

I'll add names only to `.env.example`. The setup script creates the local SQL Server passwords and never prints them.

## Verification

Each phase: build with 0 warnings, all tests, evaluation, secret scan, then the "Try it" column by hand. I report real results, including misses.

| Measure | Target |
|---|---|
| Right chunk in the top 5 | At least 29 of 30 after reranking. Hybrid alone has 27 today |
| Answers with the right figure and source | At least 27 of 30 |
| Questions without an answer | All 5 declined |
| Content from another access group, cache included | 0 |
| Prompt attacks blocked | At least 18 of 20, with none of the 30 normal questions blocked |
| Wrong cache matches on near-identical question pairs | 0 |
| SQL that changes data, or runs for a non-executive | 0 |
| First progress event, cached answer, full answer | 1 s, 1 s, 15 s for 95% of questions |

Failures tested on purpose: Azure, Redis, Serper, SQL Server and Qdrant down, a cancelled reply, and a restart in the middle of a chat.

## Risks

| Risk | Response |
|---|---|
| The reranker doesn't improve results | Measured in phase 3. If it's worse, I tell you before continuing |
| Checking first makes answers feel slow | Live steps, small model for checks, cache |
| Generated SQL runs but is wrong | Fixed functions first, and the SQL is shown with the answer |
| Demo without internet | Azure is still needed. Only repeated questions come partly from the cache |
| Ten branches drift apart | Fixes only move forward, with tests on every branch |

## Phase 0: files

| File | Contents |
|---|---|
| `docs\rag-post-rag\requirements.md` | Business, technical and quality requirements, numbered |
| `docs\rag-post-rag\architecture.md` | Component and sequence diagrams |
| `docs\rag-post-rag\specs\overview.md` | Phase list, status, and a glossary for students |
| `docs\rag-post-rag\specs\phase-01-grounded-answer.md` to `phase-10-full-stack.md` | Full specification for every phase: goal, ideas explained, decisions, design, files, settings, build steps, tests, manual checks, common questions |
| `docs\rag-post-rag\demo\phase-00.md` | What the switch script prints |
| `docs\prompts\008-stage-b-planning.md` | Your request, the questions and your answers |
| `docs\prompts\009-…` to `018-…` | The 10 phase prompt files described above |
| `.claude\commands\phase-00.md` to `phase-10.md`, `demo-prepare.md` | Slash commands |
| `scripts\demo\switch-phase.ps1`, `prepare.ps1` | Until a branch exists, the script says that phase isn't built yet |
| `README.md`, `CHANGELOG.md` | Status and links |

**Checks for phase 0:** all 10 specs and prompts exist and agree with this plan, links and diagrams work, `/phase-00` runs, a missing phase gives a clear message, and uncommitted changes stop the switch.

**Not part of this plan:** `docs\implementation-plan.md` describes another app. Don't commit it.

Commits happen only when you ask. Each phase goes to its own branch after your review.
