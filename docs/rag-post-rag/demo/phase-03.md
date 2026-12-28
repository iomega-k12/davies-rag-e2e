# Phase 3: Reranking and context

**What's new:** a small model on this computer sorts the search results again, and a token limit decides how much text goes into the prompt.

## Open these files

| File | Shows |
|---|---|
| `src\Rag.Core\Reranking\CrossEncoderReranker.cs` | The question and a text are read together |
| `src\Rag.Core\Context\ContextBuilder.cs` | What goes into the prompt, and in which order |
| `src\Rag.Core\Context\ContextCompressor.cs` | Shortening without changing a sentence |
| `samples\08-reranking.cs` | The same results, before and after |

## Try it

```powershell
dotnet run samples\08-reranking.cs
dotnet run --project src\Rag.Cli -- ask --user us --show-ranking "HO-120"
dotnet run --project src\Rag.Cli -- ask --user us --no-rerank "HO-120"
dotnet run --project src\Rag.Cli -- ask --user exec "What was the net profit in 2025?"
dotnet run --project src\Rag.Cli -- evaluate ranking
```

**Point out:**

- In the sample, the right section moves from place 11 to place 1. Phase 1 couldn't answer this question.
- The reranker needs no service and no internet. The file is in the repository.
- For the net profit, the step "Fit" shows the tokens before and after shortening.

**Next:** `/phase-04` checks questions and answers for attacks and mistakes.
