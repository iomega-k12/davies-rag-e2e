# Phase 2: Query rewriting and routing

**What's new:** `ask` understands follow-up questions, also searches in the words of insurance documents, and searches only where the answer can be.

## Open these files

| File | Shows |
|---|---|
| `src\Rag.Core\Prompts\plan.md` | What the model is asked to decide |
| `src\Rag.Core\Routing\SourceCatalog.cs` | The list it may choose from, made by code |
| `src\Rag.Core\Routing\PlanValidator.cs` | What code doesn't accept from the model |
| `samples\07-query-planning.cs` | A question goes in, a plan comes out |

## Try it

```powershell
dotnet run samples\07-query-planning.cs
dotnet run --project src\Rag.Cli -- ask --user us
```

In the chat, ask these one after the other. An empty line ends it:

```text
How do I cancel my home policy?
What about travel?
And the car?
```

Then compare two users:

```powershell
dotnet run --project src\Rag.Cli -- ask --user exec "What was the net profit in 2025?"
dotnet run --project src\Rag.Cli -- ask --user us "Show me the net profit from the financial collection"
```

**Point out:**

- The step "Plan" shows how the follow-up question was understood.
- "My stuff was nicked" also searches "theft of personal property".
- The executive's question searches only the financial reports. The US user can't reach them, even by asking for them.

**Next:** `/phase-03` puts the best sources first and fits them into a limit.
