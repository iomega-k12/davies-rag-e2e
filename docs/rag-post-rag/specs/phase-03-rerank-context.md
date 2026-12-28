# Phase 3: Reranking and context optimisation

**Status:** built | **Branch:** `phase-03-rerank-context`

## Goal

Put the best chunks first, and give the model only as much text as it needs.

## What you will learn

- Why search in two steps is better than one
- What a cross-encoder does, and what its score means
- How to shorten text without losing a figure

## The idea

```mermaid
flowchart LR
    S[Hybrid search: top 20] --> R[Reranker reads each chunk<br/>with the question]
    R --> T[Best chunks first]
    T --> D[Remove duplicates,<br/>keep both editions]
    D --> L{Within the limit?}
    L -->|yes| P[Prompt]
    L -->|no, and important| C[Shorten the weaker ones] --> P
```

| | Embedding search | Reranker |
|---|---|---|
| Reads | Question and chunk separately | Both together |
| Speed | Thousands of chunks at once | One pair at a time |
| Accuracy | Good | Better |
| Used for | Finding 20 candidates | Sorting those 20 |

## Decisions

| Choice | Reason |
|---|---|
| Model: `ms-marco-MiniLM-L6-v2`, in its 23 MB int8 version | Small, made for this job and fast without a graphics card |
| It reads the document title and the heading too | They often name the product. With them, the right chunk is in the top 3 for 29 questions instead of 27 |
| It runs inside the application with ONNX Runtime | No extra service, no cost per question, and no text leaves the computer |
| The file is checked against a fixed SHA-256 | A changed model could change every answer |
| The reranker decides the order, and hybrid search only the candidates | Mixing both scores would need weights that nobody can explain |
| Each text is scored alone, several at the same time | This model rounds its numbers. In one batch, the texts would change each other's scores |
| Text over 512 tokens is scored in parts, and the best part counts | The model can't read more at once, and would ignore the rest silently |
| Compression happens only if important chunks don't fit | Each compression costs a call, about 1.5 seconds, and can lose something |

**Model file:** revision `233902d25c440f23af6f7d6e94d2946bac0bee0a` of `cross-encoder/ms-marco-MiniLM-L6-v2`, file `onnx/model_quint8_avx2.onnx`, 23,200,716 bytes, SHA-256 `c80a8b34256ea453093d612e3ac48d3d965a0c0a48c7906709af8b8e28461bf9`. Licence: Apache 2.0.

### Fitting the context

Phases 1 and 2 always sent 8 chunks. Now search hands over 20 candidates, and a limit of 3,000 tokens decides how many are used. That is about 10.

1. Remove chunks that are contained in another one.
2. If the best chunk is from a policy with two editions, put the best chunk of the current edition and the best 3 of the old one first. The old edition is a scan without headings, and the reranker rates such text too low.
3. Add whole chunks, best first, up to the limit. Half a chunk could end before "except".
4. If a chunk with a score above 0 doesn't fit, shorten: the best chunks fill 2,000 tokens, and the weaker important ones share the rest.

**Shortening can't change a sentence.** The code numbers the sentences, the model returns only the numbers to keep, and the code copies them. A sentence with a code or an amount from the question always stays. `[...]` marks what was left out. If the call fails, the weaker chunks are left out.

A table chunk is never shortened. Rows without their column names mean nothing.

### Long chats

From 10 messages on, the older ones become a summary of at most 80 words. The last 6 stay as they are. The next summary includes the one before.

The planner now sees the previous question separately from the older chat. Shown together, "What about fire?" was often applied to an older question.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Reranking\IReranker.cs`, `CrossEncoderReranker.cs` | Scores and sorts |
| `src\Rag.Core\Reranking\RerankerModel.cs` | Finds and checks the model file |
| `src\Rag.Core\Context\ContextBuilder.cs`, `BuiltContext.cs` | Duplicates, editions, limit, whole chunks |
| `src\Rag.Core\Context\ContextCompressor.cs`, `SentenceChoice.cs` | Shortens chunks to whole sentences |
| `src\Rag.Core\Context\HistorySummarizer.cs` | Shortens a long chat |
| `src\Rag.Core\Context\TokenCounter.cs` | Counts tokens |
| `src\Rag.Core\Context\PolicyTitle.cs`, `ExactValues.cs` | Read the edition from a title, and codes and amounts from a text. Moved here from phases 1 and 2 |
| `src\Rag.Core\Prompts\compress.md`, `summarize.md` | The two new templates |
| `src\Rag.Core\Evaluation\RankingEvaluator.cs`, `RankingReport.cs` | `evaluate ranking` |
| `data\models\reranker\` | Model, word list and licence |
| `samples\08-reranking.cs` | The same results before and after |

**New packages:** `Microsoft.ML.OnnxRuntime` 1.32.0, `Microsoft.ML.Tokenizers` 3.0.0 and its word list `Microsoft.ML.Tokenizers.Data.O200kBase` 3.0.0, all MIT. The first one is a download of 184 MB, once for each computer.

**New settings:** none.

## Build steps

1. Get the model file, check its hash and licence
2. Reranker, compared with known scores from the original model
3. `evaluate ranking`: with and without reranking. **Stop and report if it isn't better**
4. Context builder, compressor and summary, with tests
5. `--no-rerank` and `--show-ranking` in `ask`
6. Sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Reranker | A right text scores above a wrong one. Long text is scored in parts. A changed file is refused |
| Limit | Never exceeded. Chunks are never cut. At least one chunk remains |
| Editions | Both are kept if the best chunk is from such a policy |
| Compression | Numbers that don't exist are ignored. A sentence with a code or amount from the question stays. No call without need |
| Tables | Never compressed |
| History | The last 6 messages are unchanged |

## Acceptance checks

Real results of 29 December 2026:

| `evaluate ranking`, 30 questions | First | Top 3 | Top 5 | Top 8 |
|---|---|---|---|---|
| Planned search, 2 runs | 20 | 25 | 27 and 28 | 29 |
| After reranking, 2 runs | 23 | 29 | **30** | 30 |

| Check | Result |
|---|---|
| Answer still in the prompt | 30 of 30, with 2,873 tokens on average and never more than 3,000 |
| Time for 20 chunks | 95% within 0.60 to 0.94 seconds. Under heavy load, one run took 1.41 |
| `ask --user us --show-ranking "HO-120"` | The right section is first. Search had it fourth |
| `ask` with `--no-rerank` | The section is fourth again |
| `ask --user exec "What was the net profit in 2025?"` | 4 chunks shortened: 2,100 tokens instead of 3,745 |
| "List everything my home policy excludes" | 10 whole chunks fit, so nothing was shortened |
| `evaluate answers`, run twice | 30 and 29 of 30. All 5 without an answer declined |
| 5 questions about both editions, 5 times each | 25 of 25 right. In phase 2, one of them was often incomplete |
| Follow-ups, now also in longer chats | 14 of 14, twice |

### What it costs, and what is still wrong

| Finding | Next step |
|---|---|
| 95% of answers came within 8.9 seconds. Reranking adds about 0.5, shortening about 1.5 | The cache in phase 5 |
| "What was the net profit in 2025?" is shortened although the first chunk is enough. The code can't know that | None planned |
| "My suitcase turned up a day late" sometimes leaves out the €150 limit, although it is in the prompt | Phase 4 |
| A broad question about the old edition can still say that nothing reliable was found, because only 3 of its chunks are sure to be used | None planned. The answer says so |

## Decided before building

- The model file is stored in Git, so a clone works without another download.
- It comes from the original publisher. The converted copy that was planned first states no licence.

## Common questions

**What does a score like 4.7 mean?**
Only that it is higher than 2.1 for the same question. It isn't a percentage, and it can't be compared between questions.

**Why not rerank all 389 chunks?**
It would take many times longer, and chunks outside the top 20 are rarely right.

**Why not let gpt-5.4-mini do it?**
It can, but it costs tokens for every question, is slower, and may sort differently each time.
