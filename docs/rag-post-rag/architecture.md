# Architecture: Stage B (RAG and Post-RAG)

**Status:** built. This is the design after phase 10. More detailed diagrams, with the names of the classes, are in the [post-RAG architecture](../post-rag-architecture.md). Each phase adds a part, see the [overview](specs/overview.md).

How documents are read, split and stored is in the [Stage A architecture](../pre-rag-architecture.md).

## The parts

```mermaid
flowchart LR
    User([User]) --> UI[React UI]
    UI --> API[REST API]
    Dev([Developer]) --> CLI[Command line]

    subgraph Core[Rag.Core]
        Pipe[Answer pipeline]
    end

    API --> Agent[MAF agent]
    Agent --> Tools[Weather, time and<br/>preference tools]
    API --> Pipe
    Agent -->|context provider| Pipe
    CLI --> Pipe

    Pipe --> Azure[Azure OpenAI]
    Pipe --> Qdrant[(Qdrant<br/>US, EU, financial)]
    Pipe --> Insurance[(SQL Server<br/>insurance data)]
    Pipe --> Serper[Serper<br/>online search]
    Pipe --> Redis[(Redis<br/>semantic cache)]
    API --> Chats[(SQL Server<br/>users and chats)]
    Tools --> Weather[Open-Meteo]
```

- **All RAG logic is in `Rag.Core`.** The command line and the API are two ways to use it.
- **The agent writes the answer** in the API. In the command line, a direct model call does. Everything before and after is the same code.
- **There is one way to each data source,** through the pipeline. So there is also only one place for each access check.

## What happens to a question

```mermaid
flowchart TB
    Q[Question] --> G1{Input guard}
    G1 -->|blocked| No1[Refuse]
    G1 -->|fine| RW[Rewrite with<br/>chat history]
    RW --> C{In the cache?}
    C -->|yes| Out[Answer with sources]
    C -->|no| Plan[Plan and route]
    Plan --> S[Search all chosen<br/>sources at once]
    S --> RR[Rerank]
    RR --> E{Enough?}
    E -->|no, up to 3 rounds| Plan
    E -->|nothing found| No2[Decline]
    E -->|yes| Fit[Fit the context]
    Fit --> Gen[Write the answer]
    Gen --> H{Supported by<br/>the sources?}
    H -->|no, first time| Gen
    H -->|no, second time| No2
    H -->|yes| G2{Output guard}
    G2 -->|blocked| No1
    G2 -->|fine| Save[Store in the cache] --> Out
```

| Half | Steps | Method |
|---|---|---|
| Before writing | Guard, rewrite, cache, plan, search, rerank, fit | `PrepareAsync` |
| After writing | Hallucination check, output guard, cache | `CheckAsync` |

Some steps run at the same time to save seconds: the guard's model with rewriting, planning and the cache lookup, and the hallucination check with the output guard. The result is the same as in the diagram. If the guard says no, the other results are thrown away.

A first question is looked up in the cache without rewriting, because there is no history to add. If exactly the same text was answered before, for the same access group, the guard's model is skipped too: only questions that passed it are stored.

`PrepareAsync` can also end early with a finished reply: a refusal, a decline or a cached answer. Then no answer is written.

## One message through the API

```mermaid
sequenceDiagram
    actor User
    participant UI
    participant Chat as ChatService
    participant Pipe as Answer pipeline
    participant Agent as MAF agent
    participant DB as Chat database

    User->>UI: Question
    UI->>Chat: POST .../messages/stream
    Chat->>DB: Load the chat, check its owner
    Chat->>Pipe: PrepareAsync
    Pipe-->>UI: step events, live
    alt Refused, declined or cached
        Pipe-->>Chat: Finished reply
    else Sources found
        Pipe-->>Chat: Sources and prompt
        Chat->>Agent: Run on a copy of the chat
        Agent-->>Chat: Draft
        Chat->>Pipe: CheckAsync
        Pipe-->>Chat: Supported, or what is wrong
        Note over Chat,Agent: Not supported: once more, from the same saved chat
    end
    Chat->>DB: Save the accepted reply only
    Chat-->>UI: text, sources, done
```

The words appear only after the check. The user sees progress until then, but never a wrong draft.

## Security layers

| Layer | What it stops |
|---|---|
| Input guard | Prompt attacks and unrelated questions |
| Access rules in code | Searching anything the user may not see, whatever the model asks for |
| Filter on every chunk | A chunk that ended up in the wrong collection |
| Read-only SQL login and `SELECT` check | Changing data, or reading the chat database |
| Source text marked as data | Instructions hidden in a document or on a website |
| Private details removed | Customer data reaching a search engine |
| Cache kept apart by access group | One user's answer shown to another group |
| Hallucination check | Invented figures and claims |
| Output guard | Private data in an answer |

No layer is perfect, so none is trusted alone.

## Containers

| Service | Image | Port on this computer | From phase |
|---|---|---|---|
| `qdrant` | Qdrant v1.21.0 | 6333, 6334 | Stage A |
| `pipeline` | Built from the root `Dockerfile` | None | Stage A |
| `redis` | Redis 8.12.2, in memory only | 6379 | 5 |
| `sqlserver` | SQL Server 2025 CU9 | 14330 | 6 |
| `api` | Built from `src\api` | 5080 | 8 |
| `ui` | Built from `src\ui`, with nginx | 3000 | 9 |
| `database-setup` | The same as `sqlserver`. A job that runs once | None | 10 |
| `first-ingest` | The same as `pipeline`. A job that runs once | None | 10 |

SQL Server uses 14330, because other projects often use the normal port 1433.
