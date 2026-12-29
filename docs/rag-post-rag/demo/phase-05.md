# Phase 5: Semantic cache

**What's new:** a checked answer is kept in Redis for a day. The same question gets it at once, and the same question in other words after a short comparison.

## Open these files

| File | Shows |
|---|---|
| `src\Rag.Core\Caching\AnswerCache.cs` | Same text, then meaning, then a model |
| `src\Rag.Core\Caching\CacheKey.cs` | What keeps two groups apart |
| `src\Rag.Core\Caching\ExactTerms.cs` | Differences that embeddings hardly notice |
| `samples\10-semantic-cache.cs` | One stored answer, five questions |

## Try it

```powershell
dotnet run samples\10-semantic-cache.cs
dotnet run --project src\Rag.Cli -- cache --clear
dotnet run --project src\Rag.Cli -- ask --user us "How much do you pay if my wedding ring is stolen?"
dotnet run --project src\Rag.Cli -- ask --user us "How much do you pay if my wedding ring is stolen?"
dotnet run --project src\Rag.Cli -- ask --user us "What do I get if somebody steals my wedding ring?"
dotnet run --project src\Rag.Cli -- ask --user exec "How much do you pay if my wedding ring is stolen?"
dotnet run --project src\Rag.Cli -- cache
dotnet run --project src\Rag.Cli -- evaluate cache
```

**Point out:**

- In the sample, the pair with the similarity 0.97 is the wrong one, and the pair with 0.74 is right. Ask the group for a good limit before showing the result.
- The second `ask` takes 0.1 seconds, without any model. The third takes about 3.
- The executive asks exactly the same question and doesn't get the stored answer.
- Stop Redis with `docker compose stop redis` and ask again: it still works. Then start it with `docker compose start redis`. The cache is empty.

**Next:** `/phase-06` answers questions about customers, policies and claims from a database.
