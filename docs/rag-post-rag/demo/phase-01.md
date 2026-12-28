# Phase 1: Grounded answers

**What's new:** the `ask` command. It gives the found text to a model, and returns a written answer with its sources, or declines.

## Open these files

| File | Shows |
|---|---|
| `src\Rag.Core\Prompts\answer.md` | The complete prompt template |
| `src\Rag.Core\Answering\AnswerPipeline.cs` | What happens before and after the model writes |
| `src\Rag.Core\Answering\PolicyEditions.cs` | A check in code, because the prompt alone wasn't enough |
| `samples\06-grounded-answer.cs` | The whole idea in one file |

## Try it

```powershell
dotnet run samples\06-grounded-answer.cs
dotnet run --project src\Rag.Cli -- ask --user us "What is the dwelling limit?"
dotnet run --project src\Rag.Cli -- ask --user exec "What was the net profit in 2025?"
dotnet run --project src\Rag.Cli -- ask --user us "What was the net profit in 2025?"
dotnet run --project src\Rag.Cli -- ask --user us --show-prompt "HO-120"
```

**Point out:**

- The sample asks the same question twice. Without documents, the model gives a general answer. With them, it gives the 60 days of this policy.
- The dwelling limit differs between the two editions, so the answer gives both.
- The US user gets no net profit, and no hint that a report exists.

**Next:** `/phase-02` understands follow-up questions and chooses where to search.
