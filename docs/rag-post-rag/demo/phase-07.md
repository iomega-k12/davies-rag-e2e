# Phase 7: Online search, federation and the agentic loop

**What's new:** one question can use documents, the customer database and the internet together. If something is missing, the system searches again, at most 3 rounds in total.

## Open these files

| File | Shows |
|---|---|
| `src\Rag.Core\Federation\ResearchLoop.cs` | The loop and its limits |
| `src\Rag.Core\Federation\FederatedSearch.cs` | All sources at once, and what happens if one fails |
| `src\Rag.Core\Prompts\sufficiency.md` | How a model decides "is this enough?" |
| `src\Rag.Core\WebSearch\WebSearchRequest.cs`, `QueryCleaner.cs` | When a search goes online, and what never does |
| `samples\12-agentic-loop.cs` | The loop and the cleaner without Qdrant or an online search |

## Try it

```powershell
dotnet run samples\12-agentic-loop.cs
dotnet run --project src\Rag.Cli -- ask --user exec "Which customers have an active travel policy, and what does our EU travel policy say about medical costs abroad?"
dotnet run --project src\Rag.Cli -- ask --user eu "Search online for what GDPR says about deleting customer data"
dotnet run --project src\Rag.Cli -- ask --user eu "What does GDPR say about deleting customer data?"
dotnet run --project src\Rag.Cli -- ask --user exec "Search online for news about customer Asha Verma"
docker compose stop sqlserver
dotnet run --project src\Rag.Cli -- ask --user exec "Which customers have an active travel policy, and what does our EU travel policy say about medical costs abroad?"
docker compose start sqlserver
```

`evaluate federation` measures it all, and uses 3 paid online searches.

**Point out:**

- In the sample, the second search asks about the Silver plan. That word comes from the first result, not from the question.
- The step "Online" shows exactly what was sent. Without "search online" in the question, nothing is sent.
- The question about Asha Verma sends nothing: without her name, nothing useful is left.
- With SQL Server stopped, the document half is still answered, and the last sentence names the gap.

**Next:** `/phase-08` puts all of this behind a REST API.
