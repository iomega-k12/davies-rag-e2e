# Post-RAG architecture

How the parts of Stage B work together: from a question in the browser to a checked answer with sources. New to a term? See the glossary in the [overview](rag-post-rag/specs/overview.md#glossary).

How documents are read and stored is in the [pre-RAG architecture](pre-rag-architecture.md).

## Architecture

```mermaid
flowchart LR
    UI["React UI<br/>in the browser"] --> API["REST API<br/>chats, streaming"]
    CLI["ask<br/>console"] --> CORE["Answer pipeline<br/>guard, plan, search,<br/>rerank, check"]
    API --> CORE
    API <--> CHATS[("SQL Server<br/>users and chats")]

    CORE <-->|"sources, draft"| AGENT["Agent<br/>writes the answer"]
    AGENT <--> MINI["Azure OpenAI<br/>gpt-5.4-mini"]
    AGENT --> TOOLS["Tools<br/>weather, time,<br/>preferences"]
    TOOLS --> METEO["Open-Meteo<br/>weather"]

    CORE <--> DOCS[("Qdrant<br/>US, EU, financial")]
    CORE <--> CUST[("SQL Server<br/>customers, claims")]
    CORE <--> CACHE[("Redis<br/>semantic cache")]
    CORE <-->|"only if asked"| WEB["Serper<br/>online search"]
    CORE <--> AZURE["Azure OpenAI<br/>all three models"]

    classDef cli fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef api fill:#cffafe,stroke:#0891b2,color:#164e63
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef web fill:#ffedd5,stroke:#ea580c,color:#7c2d12

    class UI,CLI cli
    class API,AGENT,TOOLS api
    class CORE core
    class AZURE,MINI azure
    class DOCS,CUST,CACHE,CHATS store
    class WEB,METEO web
```

| Colour | Meaning |
|---|---|
| Blue | Where a question comes from |
| Light blue-green | The REST API, `Rag.Api` |
| Green | The shared library, `Rag.Core` |
| Purple | Azure OpenAI |
| Red | Databases, which run in Docker |
| Orange | Other services on the internet |
| Grey | What the user gets back |

- **All RAG logic is in `Rag.Core`.** The API and the console use the same pipeline. Only the writing differs: in the console, a direct model call replaces the agent, and there are no tools.
- **The two SQL Server databases are separate.** The login that reads customers can't open the chats. Preferences are stored with the users and chats, and a tool can read and change them.

| Model | Job |
|---|---|
| `gpt-5.4-mini` | Plans, writes, shortens, writes SQL, and checks each claim |
| `gpt-5.4-nano` | The guards: is this question allowed, and may this answer be shown? |
| `text-embedding-3-small` | Turns questions into vectors, for the search and the cache |

The reranker is a fourth model. It runs inside the pipeline, without Azure.

## Components

One diagram for each part of the way. The second line in a box is the class that does the work.

### 1. Understand the question

```mermaid
flowchart TB
    Q["Question,<br/>user and chat"] --> RULES{"Obvious attack?<br/>InputRules"}
    RULES -->|yes| STOP["Fixed reply"]
    RULES -->|no| SAME{"Same text<br/>answered before?<br/>AnswerCache"}
    SAME -->|yes| HIT["Stored answer"]
    SAME -->|"no: three at once"| GUARD["Is it allowed?<br/>InputGuard, nano"]
    SAME --> PLAN["Rewrite and choose sources<br/>QueryPlanner, mini"]
    SAME --> SIM["Same meaning<br/>answered before?<br/>AnswerCache"]
    REDIS[("Redis")] <--> SAME
    REDIS <--> SIM

    ACCESS["What this user may see<br/>AccessRules, SourceCatalog"] --> PLAN
    PLAN --> VALID["Remove what isn't allowed<br/>PlanValidator"]

    GUARD -->|no| STOP
    SIM -->|yes| HIT
    GUARD -->|yes| NEXT["2. Find the sources"]
    SIM -->|no| NEXT
    VALID --> NEXT

    classDef cli fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef result fill:#f3f4f6,stroke:#4b5563,color:#111827

    class Q cli
    class RULES,SAME,SIM,ACCESS,VALID,NEXT core
    class GUARD,PLAN azure
    class REDIS store
    class STOP,HIT result
```

- **Code makes the list of sources, and the model chooses from it.** So no wording of a question can open a source that the user may not see.
- **A follow-up question goes to the cache only after the plan.** "What about travel?" means nothing until it is rewritten.
- The cache is kept apart by access group, among other things. A question that asks for an online search doesn't use it.

### 2. Find the sources

```mermaid
flowchart TB
    PLAN["Checked plan"] --> FED["Ask all chosen<br/>sources at once<br/>FederatedSearch"]

    FED --> DOC["Documents<br/>SearchService"]
    FED --> SQL["Customer records<br/>StructuredDataSource"]
    FED --> WEB["Online search<br/>WebSource"]

    DOC <-->|"access filter"| QDRANT[("Qdrant")]
    SQL --> FIT{"Does a fixed<br/>function fit?"}
    FIT -->|yes| DB[("SQL Server<br/>read-only login")]
    FIT -->|"no: the model writes SQL"| SGUARD["Only one SELECT<br/>SqlGuard"] --> DB
    WEB --> CLEAN["Remove private details<br/>QueryCleaner"] --> SERPER["Serper"]

    DOC --> RANK["Sort by relevance<br/>CrossEncoderReranker"]
    RANK --> CTX["Fit into 3,000 tokens<br/>ContextBuilder"]
    CTX --> ENOUGH{"Enough?<br/>SufficiencyChecker, mini"}
    DB -->|rows| ENOUGH
    SERPER -->|pages| ENOUGH
    ENOUGH -->|"no: new search,<br/>at most 3 rounds"| FED
    ENOUGH -->|yes| NEXT["3. Write and check"]
    ENOUGH -->|"nothing found"| DECLINE["No reliable answer"]

    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef web fill:#ffedd5,stroke:#ea580c,color:#7c2d12
    classDef result fill:#f3f4f6,stroke:#4b5563,color:#111827

    class PLAN,FED,DOC,SQL,WEB,FIT,SGUARD,CLEAN,RANK,CTX,NEXT core
    class ENOUGH azure
    class QDRANT,DB store
    class SERPER web
    class DECLINE result
```

- **The loop is what makes the system agentic** (`ResearchLoop`). A model proposes the next search. Code sets the limits.
- **If one source fails, the others still answer,** and the answer names the gap.
- Only documents are reranked and shortened. Rows from the database are complete and come first, websites come last.
- The internet is searched only if the user asks for it, and only in the first round.
- For weather, time and preferences there is nothing to search. The question goes directly to part 3.

### 3. Write and check

```mermaid
flowchart TB
    SRC["Numbered sources<br/>and the question"] --> PROMPT["Fill the template<br/>PromptTemplate"]
    PROMPT --> WRITE["Write a draft<br/>agent, mini"]
    TOOLS["Weather, time, preferences<br/>AssistantTools"] <-->|"if needed"| WRITE

    WRITE --> FORM{"Do the cited<br/>sources exist?"}
    FORM -->|"yes: both at once"| CLAIMS{"Is every claim supported?<br/>GroundingChecker, mini"}
    FORM --> OUT{"Private or harmful?<br/>OutputGuard, nano"}

    FORM -->|no| AGAIN{"First draft?"}
    CLAIMS -->|no| AGAIN
    AGAIN -->|"yes: say what is wrong"| WRITE
    AGAIN -->|no| DECLINE["No reliable answer,<br/>with the closest sources"]
    OUT -->|yes| STOP["Fixed reply"]

    CLAIMS -->|yes| OK["Accepted answer"]
    OUT -->|no| OK
    OK --> SHOW["Answer with sources"]
    OK -.->|"documents only"| REDIS[("Redis")]

    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef api fill:#cffafe,stroke:#0891b2,color:#164e63
    classDef azure fill:#ede9fe,stroke:#7c3aed,color:#4c1d95
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
    classDef result fill:#f3f4f6,stroke:#4b5563,color:#111827

    class SRC,PROMPT,FORM,AGAIN,OK core
    class TOOLS api
    class WRITE,CLAIMS,OUT azure
    class REDIS store
    class DECLINE,STOP,SHOW result
```

- **The model that writes is never trusted alone.** Code compares the figures with the cited sources, and a model checks the claims.
- An answer is accepted only if both checks agree.
- The cache stores only complete answers from documents. Customer data, websites and the weather change, and customer data is private.

### 4. The API and the page

```mermaid
flowchart TB
    subgraph Browser
        SCREEN["Screens<br/>SignIn, Chat"] --> STATE["State of the chat<br/>useChats"]
        STATE --> READ["Read the stream<br/>readEvents"]
    end

    READ <-->|"POST, then events"| NGINX["nginx<br/>page and /api"]

    subgraph Rag.Api
        END["Endpoints<br/>MessageEndpoints"] --> CHAT["One message<br/>ChatService"]
        CHAT --> WRITER["AgentAnswerWriter"]
        WRITER --> AGENT["Agent<br/>AgentFactory"]
        CTX["Rules and sources<br/>RagContextProvider"] --> AGENT
        AGENT --> TOOLS["AssistantTools"]
        CHAT --> STORE["Users and chats<br/>UserStore, ChatStore"]
    end

    NGINX <--> END
    CHAT --> CORE["Answer pipeline<br/>Rag.Core"]
    STORE <--> DB[("SQL Server<br/>users and chats")]

    classDef cli fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
    classDef core fill:#dcfce7,stroke:#16a34a,color:#14532d
    classDef api fill:#cffafe,stroke:#0891b2,color:#164e63
    classDef store fill:#fee2e2,stroke:#dc2626,color:#7f1d1d

    class SCREEN,STATE,READ,NGINX cli
    class END,CHAT,WRITER,AGENT,CTX,TOOLS,STORE api
    class CORE core
    class DB store
```

- **The page holds no access rules.** It shows what the API sends, and never receives anything that the user may not see.
- The agent gets the sources from the pipeline. It doesn't search by itself.
- There are two message endpoints, one with a stream and one with a whole reply. Both use `ChatService`, so they can't differ.

## Sequence

One message in the browser, from the question to the saved answer.

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant UI as React UI
    participant API as REST API
    participant Core as Answer pipeline
    participant Agent as Agent
    participant Azure as Azure OpenAI
    participant Redis as Redis cache
    participant Src as Qdrant, SQL Server,<br/>Serper
    participant DB as Chat database

    rect rgb(239, 246, 255)
        Note over User, DB: Part 1: understand the question
        User->>UI: Question
        UI->>API: POST .../messages/stream
        API->>DB: Whose chat is it?

        break Unknown user, someone else's chat, or still replying
            API-->>UI: Error 404 or 409
        end

        DB-->>API: Chat so far and preferences
        API->>Core: Question, user and chat
        Note over UI, Core: From here on, every step is sent to the page live

        Core->>Core: Check with rules

        opt First question of a chat
            Core->>Redis: Exactly the same text, same access?
            Redis-->>Core: Stored answer or nothing
        end

        par Is it allowed?
            Core->>Azure: Input guard
        and What is meant, and where to look?
            Core->>Azure: Plan, from the allowed sources only
        and Asked before in other words?
            Core->>Redis: Similar questions, same access
        end

        Note over Core, Azure: Stopped or found in the cache: continue with part 4
    end

    rect rgb(240, 253, 244)
        Note over User, DB: Part 2: find the sources
        loop Until it is enough, at most 3 rounds
            par All chosen sources
                Core->>Src: Search with the user's access
            end
            Src-->>Core: Chunks, rows, pages
            Core->>Core: Rerank documents and fit them into the limit
            Core->>Azure: Is this enough? What is missing?
            Azure-->>Core: Enough, or the next search
        end
        Note over Core, Azure: Nothing found: decline and continue with part 4
    end

    rect rgb(254, 252, 232)
        Note over User, DB: Part 3: write and check
        loop At most 2 drafts
            Core->>Agent: Rules, numbered sources and question
            Agent->>Azure: Write
            opt Weather, time or preferences
                Agent->>Agent: Call a tool, the result becomes a source
            end
            Azure-->>Agent: Draft
            Agent-->>Core: Draft

            Core->>Core: Do the cited sources exist?
            par Is every claim supported?
                Core->>Azure: Claims and sources
            and Private or harmful?
                Core->>Azure: Output guard
            end
            Azure-->>Core: Accepted, or what is wrong
        end

        alt Accepted, and only from documents
            Core->>Redis: Store for 24 hours
        else Both drafts rejected
            Core->>Core: Decline, and name the closest sources
        end
    end

    rect rgb(249, 250, 251)
        Note over User, DB: Part 4: show and save
        Core-->>API: Checked answer, or a fixed reply
        API-->>UI: Text, sources and cards
        UI-->>User: Answer with sources
        API->>DB: Save question, answer and steps
        API-->>UI: Done
    end
```

What to notice:

- **The user sees progress at once, but no unchecked word.** Steps are sent live. The text follows only after the checks.
- **Code decides access, never a model,** and each source checks it again: Qdrant filters every chunk, and only executives reach the customer database.
- **Time is saved by working in parallel.** The guard, the plan and the cache run together. If the guard says no, the other results are thrown away.
- **A rejected draft leaves no trace.** The second attempt starts from the saved chat, and only the accepted answer is remembered.

Simplified in the diagram: for a follow-up question, the cache is asked after the plan. For weather, time and preferences, part 2 is skipped. If Redis is down, everything works without it.

## More detail

- [Requirements](rag-post-rag/requirements.md)
- [Security layers and containers](rag-post-rag/architecture.md#security-layers)
- [Specifications of the 10 phases](rag-post-rag/specs/overview.md)
- [Measured results](rag-post-rag/results.md)
