# Phase 0: Preparation

**What's new:** the plan for Stage B. The code is still Stage A: search with access control, but no written answers yet.

## Open these files

| File | Shows |
|---|---|
| `docs\rag-post-rag\specs\overview.md` | The 10 phases and a glossary |
| `docs\rag-post-rag\architecture.md` | How the finished system works |
| `docs\prompts\009-phase-01-grounded-answer.md` | A demo prompt and a build prompt |

## Try it

```powershell
dotnet run --project src\Rag.Cli -- search --user us "Is flood damage covered?"
dotnet run --project src\Rag.Cli -- search --user exec "What was the net profit in 2025?"
dotnet run --project src\Rag.Cli -- search --user us "What was the net profit in 2025?"
```

**Point out:** the user gets pieces of text, not an answer. The last command shows that a US user can't find financial reports.

**Next:** `/phase-01` writes an answer from these pieces.
