# Phase 8: REST API with Microsoft Agent Framework

**Status:** planned | **Branch:** `phase-08-rest-api`

## Goal

Offer the assistant as a service that other applications can use, with streaming and chats that survive a restart.

## What you will learn

- What an agent framework does for you, and what it doesn't
- How a context provider brings RAG into an agent
- How to stream an answer that has to be checked first

## The idea

```mermaid
flowchart LR
    R[Request] --> C[ChatService]
    C --> P[PrepareAsync]
    P -->|sources| A[MAF agent]
    X[RAG context provider] --> A
    T[Weather, time, preferences] --> A
    A --> K[CheckAsync] --> S[Save] --> E[Stream the answer]
```

The agent replaces only the step "write the answer". The rest is the pipeline from phases 1 to 7.

| Part | Job |
|---|---|
| `ChatService` | Runs one message from start to end |
| `RagContextProvider` | Gives the prepared sources to the agent, through MAF's `AIContextProvider` |
| `PreferencesProvider` | Adds the user's preferences the same way |
| Agent tools | Weather, local time, location, and saving a preference |
| Session | MAF's saved state of a chat, stored as JSON in SQL Server |

## Decisions

| Choice | Reason |
|---|---|
| `ChatService` calls `PrepareAsync` before the agent runs | A refused or cached question needs no agent. A context provider can't stop a run |
| Each attempt starts from the saved session | A rejected draft must not stay in the chat's memory |
| Found text isn't saved in the session | It would be sent again with every later message, even after access changes |
| The checked answer is sent in small pieces | Users see it appear quickly. These aren't live tokens, because nothing leaves before the check |
| Progress events are live | The first one arrives within a second |
| Customer lookups stay in the pipeline, not in agent tools | One way to the database means one access check |
| The user ID never comes from the model | Tools get it from the request |
| Weather, time and preferences skip the search | The planner returns "no sources needed". The input guard allows these topics from this phase on |
| Answers that use a tool aren't cached | Weather and time change |

## API

All paths start with `/api`. JSON uses camelCase.

| Method and path | Success | Errors |
|---|---|---|
| `POST /sign-in` with `{ "userId" }` | 200: user and preferences | 400, 404 for an unknown ID |
| `GET /users/{userId}/preferences` | 200: all eight | 404 |
| `PUT /users/{userId}/preferences` | 200: saved values. `null` clears one | 400 with errors per field, 404 |
| `GET /users/{userId}/chats` | 200: ID, title and time, newest first | 404 |
| `GET /users/{userId}/chats/{chatId}` | 200: messages with sources and cards | 404 |
| `POST /users/{userId}/chats/{chatId}/messages` | 200: the whole reply | 400, 404, 409, 502 |
| `POST /users/{userId}/chats/{chatId}/messages/stream` | 200: `text/event-stream` | 400, 404 and 409 before the stream starts |

Outside `/api`: `GET /health/live`, `GET /health/ready` and `GET /openapi/v1.json`.

### Stream events

| Event | Data |
|---|---|
| `step` | `{ name, status, detail }`, for example "Searching US policies" |
| `tool` | `{ callId, name, status, result }` |
| `text` | `{ text }`: a piece to add |
| `sources` | `[{ number, kind, title, page, section, url }]` |
| `done` | `{ chat, fromCache }`, after saving |
| `error` | `{ message }`, then the stream ends |

### Rules

- The caller creates `chatId` as a GUID. A chat is stored after its first successful message.
- Another user's chat gives 404, so nobody learns that it exists.
- A second message while the chat is replying gives 409.
- Failed and cancelled messages aren't saved. A preference that was already saved stays.
- Errors use the standard "problem details" format, without internal details.
- Both message endpoints use the same `ChatService`. JSON collects the events.
- Ready means SQL Server and Qdrant answer. If only Redis is down, the state is "degraded", still 200.

## Data

`AssistantDb`, with its own login, separate from the insurance data:

| Table | Contents |
|---|---|
| `Users` | ID, display name, access group. Three demo users |
| `Preferences` | Eight values for each user |
| `Chats` | ID, user, title, times, session JSON |
| `Messages` | What the UI shows: text, sources, cards and steps |

| User ID | Group |
|---|---|
| `maria.lopez` | US business user |
| `lukas.weber` | EU business user |
| `ananya.rao` | Executive, as in the mockups |

## Files

| Path | Purpose |
|---|---|
| `src\api\Rag.Api\Program.cs` | Setup only |
| `src\api\Rag.Api\Endpoints\` | One file each for sign-in, preferences, chats and messages |
| `src\api\Rag.Api\Agent\` | `AgentFactory`, `RagContextProvider`, `PreferencesProvider`, tools |
| `src\api\Rag.Api\Chats\` | `ChatService`, `ChatStore`, `ChatEvents`, `ChatLocks` |
| `src\api\Rag.Api\Users\` | `UserStore`, `PreferenceRules` |
| `src\api\Rag.Api\Weather\` | `OpenMeteoClient`, the five cities |
| `src\api\Rag.Api\Health\` | Checks for each dependency |
| `src\api\Dockerfile` | Runs without administrator rights, on port 8080 inside |
| `src\Rag.Core\Configuration\folders.json` | Moved from `Rag.Cli`, because the API needs the same access rules |
| `scripts\database\04-assistant-schema.sql`, `05-assistant-login.sql` | The chat database |
| `tests\Rag.Api.Tests\` | Tests through real HTTP, with fake models |
| `docker-compose.yml` | Changed: `api`, port 5080 on this computer only |

**New packages:** `Microsoft.AspNetCore.OpenApi` 10.0.16. For tests: `Microsoft.AspNetCore.Mvc.Testing` 10.0.16.

**New setting:** `SQL_APP_PASSWORD`, created by the setup script.

**Checked in the installed MAF 1.29.0:** `ChatClientAgentOptions.AIContextProviders`, `AIContextProvider.ProvideAIContextAsync`, `SerializeSessionAsync`, `InMemoryChatHistoryProviderOptions.StorageInputRequestMessageFilter` (keeps found text out of the session) and `SetInMemoryChatHistory` (adds a cached answer to a chat).

## Build steps

1. Chat database, stores and users
2. Project with health, OpenAPI and sign-in
3. Agent, providers and tools
4. `ChatService` with JSON, then streaming
5. Locks, cancelling and errors
6. Image and Compose service
7. Tests, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Ownership | User B can't list, read or write user A's chat |
| Same reply | JSON and stream give the same final message |
| Order | `text` never comes before the check has finished |
| Second attempt | The rejected draft is in neither the session nor the reply |
| Session | Found text isn't in the saved JSON. A chat continues after a restart |
| Locks | A second message gives 409. The lock is freed after an error and a cancel |
| Tools | An unsupported city gives the list of five. An invalid preference isn't saved |
| Health | SQL Server down: not ready. Redis down: degraded |

## Acceptance checks

| Check | Expected |
|---|---|
| `curl -N` on the stream | Steps arrive one by one, then the answer |
| First progress event | Within 1 second |
| Restart the API, then ask a follow-up | It knows the chat |
| Ask as `maria.lopez` about net profit | Declined |
| Send a message as an unknown user | 404 |
| Open `/openapi/v1.json` | Every endpoint is described |
| Look through the container's log | No question, answer, customer data or key |

## To confirm before building

- Should there be a page to browse the API, or only the OpenAPI file? A page needs one more package.

## Common questions

**Why not stream tokens as the model writes them?**
The user could read a wrong figure before the check rejects it.

**What does MAF do that phases 1 to 7 didn't?**
Tool calls, chat history and saved sessions, in one consistent way.

**Is a typed user ID secure?**
No. Anyone who can open the API can act as any user. It is for demos on one computer only.
