# Stage B specifications: overview

For students who know C# but are new to RAG. Do [Stage A](../../pre-rag/specs/overview.md) first: it explains chunks, embeddings and search.

## The idea

Stage A finds pieces of text. Stage B gives them to a language model to write an answer, and then checks that answer. The hard part isn't writing. It is making sure that the answer is true, allowed and useful.

| Word | Meaning here | Phases |
|---|---|---|
| RAG | Find text, add it to the prompt, write the answer | 1 to 3 |
| Post-RAG | Check, protect and speed up answers | 4, 5 |
| Agentic RAG | The system decides where to look, and looks again if needed | 2, 6, 7 |

## Phases

| Phase | What it adds | Branch | Status |
|---|---|---|---|
| 0 | Specifications, prompts and demo switching | `phase-00-preparation` | Built |
| [1: Grounded answers](phase-01-grounded-answer.md) | Written answers with sources | `phase-01-grounded-answer` | Built |
| [2: Rewriting and routing](phase-02-rewrite-route.md) | Follow-up questions, and choosing where to search | `phase-02-rewrite-route` | Built |
| [3: Reranking and context](phase-03-rerank-context.md) | Better order, and fitting long results | `phase-03-rerank-context` | Built |
| [4: Guardrails](phase-04-guardrails.md) | Safe questions and checked answers | `phase-04-guardrails` | Built |
| [5: Semantic cache](phase-05-semantic-cache.md) | Reusing answers to similar questions | `phase-05-semantic-cache` | Built |
| [6: SQL database RAG](phase-06-sql-rag.md) | Answers from customer, policy and claim data | `phase-06-sql-rag` | Built |
| [7: Agentic federation](phase-07-agentic-federation.md) | Online search, combined sources, repeated search | `phase-07-agentic-federation` | Built |
| [8: REST API](phase-08-rest-api.md) | An agent as a service, with streaming and saved chats | `phase-08-rest-api` | Built |
| [9: React UI](phase-09-react-ui.md) | The assistant in a browser | `phase-09-react-ui` | Built |
| [10: Full stack](phase-10-full-stack.md) | Everything in Docker Compose, and the final measurements | `phase-10-full-stack` | Built |

Each branch contains all the earlier ones. A fix to an earlier phase is merged forward into the later branches.

## How to use this in a demo

Every phase is built before the demo. In Claude Code or GitHub Copilot Chat, type `/phase-03` to switch to phase 3. No code is written: the command switches the branch, starts what the phase needs and shows what to try.

Without an assistant, run `pwsh scripts\demo\switch-phase.ps1 3`, or paste the demo prompt from the phase's file in [docs\prompts](../../prompts/008-stage-b-planning.md).

## The `ask` command

Phases 1 to 7 are used from the command line. One command grows with each phase and prints every step it takes.

| Option | Effect | Phase |
|---|---|---|
| `ask --user us\|eu\|exec "question"` | Answer one question | 1 |
| `--show-prompt` | Print the complete prompt sent to the model | 1 |
| `ask --user us` without a question | Start a chat with follow-up questions | 2 |
| `--no-rerank` | Skip reranking, to compare | 3 |
| `--show-ranking` | Print the order before and after reranking | 3 |
| `--test-draft "text"` | Check this text instead of the model's first draft | 4 |
| `--no-cache` | Neither read nor write the cache | 5 |
| `--no-web` | Never search online | 7 |

`evaluate` grows too: `evaluate answers`, `routing`, `ranking`, `guardrails`, `cache`, `sql` and `federation`. Without a word after it, it measures search, as in Stage A.

## Glossary

| Term | Meaning |
|---|---|
| Prompt template | A fixed text with gaps for the question and the sources |
| Augmentation | Adding the found text to the prompt |
| Generation | The model writing the answer |
| Grounded | Every claim in the answer is supported by a source |
| Hallucination | A claim the model made up. It often sounds convincing |
| Token | A piece of a word. Models count and charge in tokens |
| Context window | How many tokens a model can read at once |
| Structured output | Asking the model for fixed JSON fields instead of free text |
| Query rewriting | Turning "What about travel?" into a complete question |
| Routing | Choosing which sources to search |
| Reranking | Sorting results again with a slower, more accurate model |
| Cross-encoder | A model that reads the question and a text together and scores how well they fit |
| Context compression | Shortening the found text while keeping its facts |
| Guardrail | A check before or after the model that can stop a request |
| Prompt injection | Text that tries to give the model new instructions |
| SLM | Small language model: cheaper and faster, for simple jobs |
| Semantic cache | Reusing a stored answer when a new question means the same |
| Text-to-SQL | A model writing a database query from a question |
| Federated search | Searching several different sources and combining the results |
| Agent | A program in which a model chooses the next step, within limits set by code |
| Tool | A function that the model may ask to run |
| Session | The saved state of one chat |
| MAF | Microsoft Agent Framework, the .NET library for agents used here |
| Context provider | The MAF part that adds information before the agent answers |
| SSE | Server-Sent Events: a server sending several messages over one open HTTP reply |

## More detail

- [Requirements](../requirements.md)
- [Architecture](../architecture.md)
- [The plan](../../plans/stage-b-plan.md)
- [Questions and decisions](../../prompts/008-stage-b-planning.md)
