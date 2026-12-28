# Phase 10: Full stack

**Status:** planned | **Branch:** `phase-10-full-stack`

## Goal

Start the whole system with one command on a computer that has only Docker and an `.env` file, and measure how good it is.

## What you will learn

- How several containers wait for each other
- Why "started" and "ready" are different
- How to judge an AI system with numbers instead of a feeling

## The idea

```mermaid
flowchart LR
    Q[(Qdrant)] --> I[First ingest]
    S[(SQL Server)] --> D[Database setup]
    I --> A[API]
    D --> A
    R[(Redis)] --> A
    A --> U[UI]
```

Each arrow means: starts only when the one before is ready.

## Decisions

| Choice | Reason |
|---|---|
| `docker compose up -d` starts everything | One command, as required |
| The first ingest and the database setup run once and end | They are jobs, not services. On a second start they change nothing |
| The daily pipeline still needs `--profile pipeline` | It calls Azure on a schedule. The choice from Stage A stays |
| `docker compose up -d qdrant` still starts only Qdrant | Stage A's instructions change by one word, and are updated |
| Passwords are created by a script before the first start | Compose can't create them, and defaults in Git would be known to everyone |
| Images have the phase as their tag | A demo can switch without building |

## Design

| Service | Ready when | If it isn't |
|---|---|---|
| `qdrant` | Its ready address answers | The API waits |
| `sqlserver` | A test query works | The API waits |
| `redis` | It answers `PING` | The API starts anyway, without the cache |
| `api` | `/health/ready` | The UI waits |
| `ui` | Its start page loads | |

- Only the UI and, for the demo, the API's port are needed from outside. All ports accept connections from this computer only.
- Containers run without administrator rights, except where Microsoft's or another official image needs them.
- Every service has a memory limit, so one can't slow down the whole demo.

## Files

| Path | Purpose |
|---|---|
| `docker-compose.yml` | Changed: checks, order, limits, two one-time jobs |
| `scripts\setup.ps1` | Checks `.env` names, creates local passwords, starts everything |
| `scripts\smoke-test.ps1` | Signs in, asks one question both ways, checks access |
| `src\Rag.Core\Evaluation\ScoreCard.cs` | `evaluate all`: one table of all targets |
| `docs\rag-post-rag\results.md` | The measured results, including misses |
| `README.md`, `TROUBLESHOOTING.md`, `SECURITY.md`, `CONTRIBUTING.md`, `CHANGELOG.md` | Changed: Stage B |

**New packages and settings:** none.

## Build steps

1. Ready checks and start order
2. One-time jobs
3. Setup and smoke test scripts
4. Start in an empty clone with empty volumes
5. `evaluate all`, twice, and record the results
6. Break one service at a time
7. All documents, demo images and a rehearsal of `/phase-00` to `/phase-10`

## Checks

| Check | Expected |
|---|---|
| New clone, `.env`, `scripts\setup.ps1` | The UI works on `http://localhost:3000` |
| `docker compose down`, then `up -d` | Chats and documents are still there |
| Smoke test | All steps pass |
| Stop Redis, SQL Server, Qdrant and the API in turn | The behaviour described in each phase, with a clear message in the UI |
| Block Azure | A clear message. Nothing hangs |
| Look for keys in images, logs and Git history | None |
| `evaluate all` | Every target of the [requirements](../requirements.md), met or reported as missed |
| Switch through all phases, forwards and backwards | Each takes under 30 seconds and works |

## To confirm before building

- Should `master` receive phase 10 at the end? Recommended: yes, after the rehearsal. The branches stay for demos.

## Common questions

**Can this go to production like this?**
No. The list "Needed before production" in the [requirements](../requirements.md) shows what is missing, starting with a real sign-in.

**Why measure twice?**
Model answers vary a little. Two runs show whether a result is stable or lucky.
