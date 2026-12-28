# Phase 3: Reranking and context optimisation

**Status:** planned | **Branch:** `phase-03-rerank-context`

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
    T --> D[Remove duplicates]
    D --> L{Within the limit?}
    L -->|yes| P[Prompt]
    L -->|no| C[Compress] --> P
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
| It runs inside the application with ONNX Runtime | No extra service, no cost per question, and no text leaves the computer |
| The file is checked against a fixed SHA-256 | A changed model could change every answer |
| The reranker decides the order, and hybrid search only the candidates | Mixing both scores would need weights that nobody can explain |
| Text over 512 tokens is scored in parts, and the best part counts | The model can't read more at once, and would ignore the rest silently |
| Compression happens only above the limit | Each compression costs a call and can lose something |

**Model file:** revision `a09144355adeed5f58c8ed011d209bf8ee5a1fec` of `Xenova/ms-marco-MiniLM-L-6-v2`, file `onnx/model_int8.onnx`, 23,012,404 bytes, SHA-256 `a13ec391ca99f49886694e12d3e800521f36d4267d7d448c34421c541a2baf50`.

### Fitting the context

Phase 1 always sends 8 whole chunks (`AnswerPipeline.SourceCount`). A token limit replaces that fixed number here. Measure `evaluate answers` before and after, because fewer sources gave worse answers in phase 1.

Keep both editions of a policy if both are among the candidates. In phase 2, the 2009 edition sometimes fell out of the 8 sources, and the answer then didn't mention it.

1. Remove chunks that are contained in another one.
2. Add whole chunks, best first, up to 3,000 tokens. Half a chunk could end before "except".
3. If an important chunk doesn't fit, compress it: the model copies only the sentences that matter for the question.
4. Check the result in code. Every sentence must exist in the original, and sentences with amounts or codes from the question must still be there. If not, use the original and drop the weakest chunk instead.

A table chunk is never compressed. Rows without their column names mean nothing.

A long chat is shortened in the same step: older messages become a short summary, and the last 6 stay as they are.

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Reranking\IReranker.cs`, `CrossEncoderReranker.cs` | Scores and sorts |
| `src\Rag.Core\Reranking\RerankerModel.cs` | Finds and checks the model file |
| `src\Rag.Core\Context\ContextBuilder.cs` | Duplicates, limit, whole chunks |
| `src\Rag.Core\Context\ContextCompressor.cs` | Compresses and checks the result |
| `src\Rag.Core\Context\HistorySummarizer.cs` | Shortens a long chat |
| `src\Rag.Core\Context\TokenCounter.cs` | Counts tokens |
| `data\models\reranker\` | Model, word list and licence |
| `samples\08-reranking.cs` | The same results before and after |

**New packages:** `Microsoft.ML.OnnxRuntime` 1.32.0 and `Microsoft.ML.Tokenizers` 3.0.0. Check both licences first.

**New settings:** none.

## Build steps

1. Get the model file, check its hash and licence
2. Reranker, compared with known scores from the original model
3. `evaluate` with and without reranking. **Stop and report if it isn't better**
4. Context builder, compressor and summary, with tests
5. `--no-rerank` and a before and after table in `ask`
6. Sample, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Reranker | A right text scores above a wrong one. Long text is scored in parts. A changed file is refused |
| Limit | Never exceeded. Chunks are never cut. At least one chunk remains |
| Compression | A made-up sentence, or a lost amount or code, is rejected |
| Tables | Never compressed |
| History | The last 6 messages are unchanged |

## Acceptance checks

| Check | Expected |
|---|---|
| `evaluate` | At least 29 of 30 in the top 5. Hybrid alone has 27 |
| `ask --user us "HO-120"` | The right section is first. Hybrid alone puts it fourth |
| `ask` with `--no-rerank` | Shows the old order |
| A question that needs many sections, such as "List everything my home policy excludes" | Compression runs, and the steps show tokens before and after |
| Time | Reranking 20 chunks takes under 1 second on this computer |

## To confirm before building

- Should the 23 MB model file be stored in Git, like the OCR language file? Recommended: yes, because then a clone works without downloading anything else.

## Common questions

**What does a score like 4.7 mean?**
Only that it is higher than 2.1 for the same question. It isn't a percentage, and it can't be compared between questions.

**Why not rerank all 389 chunks?**
It would take many times longer, and chunks outside the top 20 are rarely right.

**Why not let gpt-5.4-mini do it?**
It can, but it costs tokens for every question, is slower, and may sort differently each time.
