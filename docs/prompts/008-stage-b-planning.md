# 008: Stage B planning

**Date:** 2026-12-28 and 2026-12-29 | **Outcome:** plan agreed, and phase 0 written. No Stage B code yet.

## Prompts

| Prompt | Outcome |
|---|---|
| Requirements for Stage B: agentic RAG, semantic cache, guardrails, routing, online search, REST API, sessions, SQL database RAG, React UI and containers. Each phase on its own branch, with prompts that only switch to it | Questions below, then a plan |
| "specifications to be generated for every phases", "generate prompts ahead of time" | One specification and one prompt file for each phase |
| "you can keep the plan ready in docs\plans folder" | [The plan](../plans/stage-b-plan.md) |
| "read docs\plans\stage-b-plan.md and do phase 0" | Specifications, prompts, slash commands and switch script |

## Questions and decisions

| Question | Decision |
|---|---|
| C# 15 belongs to .NET 11. Which versions? | .NET 10 and C# 14 |
| What does "multiple vector databases" mean? | The three Qdrant collections, plus SQL Server and online search |
| How does a demo jump to a phase? | One slash command for each phase, stored in the repository |
| How does the app know who may see what? | Fixed demo users. Unknown IDs are refused |
| Which model runs the guardrails? | Rules, then `gpt-5.4-nano`. The first choice, `gpt-4.1-mini`, retires on 14 April 2027 |
| What reranks the results? | A local model |
| Who may see the customer database? | Executives only |
| When is online search allowed? | Only for public information |
| How many phases? | 10, with RAG first, then API, UI and containers |
| How close to the mockups? | All screens, including weather and preferences. Sources and steps are added, and cards show the insurance customers |
| What if an answer fails the hallucination check? | Written once more, then declined |
| Check first or stream first? | Check first. Progress streams live |
| Fixed functions or generated SQL? | Functions first, generated SQL if none fits |
| What is in a prompt file? | A demo prompt and a build prompt, clearly separated |

## Decided while writing the specifications

| Point | Decision | Reason |
|---|---|---|
| Customer lookups | Only in the pipeline, not also as agent tools | One way to the database means one access check |
| Model calls | `IChatClient` instead of extending `ITextGenerator` | The agent framework needs it anyway |
| A second attempt at an answer | Starts from the saved chat | A rejected draft must not stay in the chat's memory |
| Cache lookup | A first question isn't rewritten before it | Otherwise a cached answer would be slow |
| Generated SQL | May name only the three known tables | Otherwise SQL Server's system views could be read |

## Checks

| Check | Result |
|---|---|
| Specifications and prompts | 10 of each, with the same names as the branches |
| Links in all documents | 0 broken |
| Diagrams | All 13 are drawn without errors |
| Missing phase, uncommitted changes, missing setting, Docker not running | Each stops the switch with a clear message, before anything changes |
| Switching forwards and backwards, and preparing all phases | Correct with real containers, in a separate clone with mock phases. Each switch took 3 to 4 seconds. Real phases have more to build and start, so they are measured again |
| `/phase-00` and a missing phase in Claude Code | Correct, after one fix: the commands now ask for the Bash tool, because the PowerShell tool can't start PowerShell again |
