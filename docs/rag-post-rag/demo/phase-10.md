# Phase 10: Full stack

**What's new:** one command starts the whole system, and one measures it.

## Open these files

| File | Shows |
|---|---|
| `docker-compose.yml` | Who waits for whom, and the two jobs that run only once |
| `scripts\setup.ps1` | From an empty computer to a running system |
| `scripts\smoke-test.ps1` | The whole system checked through the address of the browser |
| `src\Rag.Core\Evaluation\ScoreCard.cs` | One table for all targets |
| `docs\rag-post-rag\results.md` | The measured results, including misses |

## Try it

Stop everything, start it again, and look at the order:

```powershell
docker compose down
docker compose up -d
docker compose ps --all
```

Open <http://127.0.0.1:3000>: the chats are still there. Then:

```powershell
pwsh scripts\smoke-test.ps1
docker compose stop redis
docker compose up -d
```

While Redis is stopped, ask the same question twice in the browser. It is answered both times, only slower.

Only if there is time, because it takes several minutes and uses 3 paid online searches:

```powershell
dotnet run --project src\Rag.Cli -- evaluate all
```

**Point out:**

- `database-setup` and `first-ingest` show "Exited (0)". They are jobs, and the API started only after both had ended well.
- "Started" isn't "ready": SQL Server runs for seconds before it accepts a login.
- The results name the misses too. A system that writes text is judged by numbers, not by one good example.

**This was the last phase.** `/phase-00` goes back to the start.
