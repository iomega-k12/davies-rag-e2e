# Slice 6: Scheduled container

**Status:** built

## Goal

Keep the search up to date automatically, and measure it against the agreed targets.

## What you will learn

- Processing only what changed
- The difference between hiding data and deleting it
- Running a .NET app in a container without putting secrets in it
- Measuring search quality with test questions

## The problem

Until now, `ingest` processed every PDF each time, and a deleted PDF stayed in the search forever. Somebody also had to remember to run it.

## How it works

For each PDF, the app compares the file and its details with what is stored in Qdrant:

```mermaid
flowchart TD
    P[PDF in the folder] --> S{Stored before?}
    S -->|No| A[Added: version 1]
    S -->|Yes| C{Same as a stored version?}
    C -->|No| U[Updated: add a new version,<br/>then hide the old one]
    C -->|Yes, visible| N[Unchanged: do nothing]
    C -->|Yes, hidden| R[Restored: show it again]
    D[Stored, but the PDF is gone] --> H[Hidden]
```

Only "Added" and "Updated" call Azure, so only they cost money.

## Design and reasons

| Choice | Reason |
|---|---|
| A PDF is compared by its file hash, title, product and access rule | A new title or access rule must reach the stored chunks too, even if the PDF is the same |
| Old and deleted content is hidden with `is_active = false` | A mistake can be undone at no cost. Search has ignored hidden chunks since slice 1 |
| The new version is stored before the old one is hidden | If Azure fails halfway, people still find the old version |
| If no PDFs are found at all, nothing is hidden | That is more likely a wrong folder than a decision to delete everything |
| A changed PDF that can't be read is reported, and its old version stays | Slightly old text is better than none, but someone must know |
| One bad file doesn't stop a run. An Azure or Qdrant error does | The error would affect every file |
| `purge` only counts, and `purge --yes` deletes | Deleting can't be undone |
| The schedule is part of the app, using the Cronos package | One container and one setting. Cronos handles time zones and daylight saving |
| The container starts only when you ask for it | It calls Azure, so nobody should start it by accident |

## The container

| Choice | Reason |
|---|---|
| Two stages in the `Dockerfile` | The final image has the app, but not the source code or the .NET SDK |
| `.dockerignore` allows only what the build needs | `.env` never reaches Docker, so it can't end up in the image |
| Settings arrive as environment variables when the container starts | The same image works with any key |
| `data` is mounted read only | The pipeline can't change or delete a document |
| It runs as a normal user and opens no ports | Less damage is possible if something goes wrong |
| A few Ubuntu libraries are installed | Tesseract needs them on Linux. Its own files come with the package |
| The log has one JSON object per line | Monitoring tools can read it |

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Pipeline\VersionPlan.cs` | Decides what happens to one PDF. Start reading here |
| `src\Rag.Core\Pipeline\IngestPipeline.cs` | Carries out the plan for every PDF |
| `src\Rag.Core\Storage\ChunkStore.cs` | Adds, shows, hides and purges chunks |
| `src\Rag.Core\Pipeline\RunSchedule.cs`, `PipelineScheduler.cs` | When to run, and when to try again |
| `src\Rag.Core\Evaluation` | Asks the test questions and measures the results |
| `src\Rag.Cli\Commands` | `ingest`, `schedule`, `purge` and `evaluate` |
| `data\evaluation\questions.json` | 30 questions with known answers and 5 without one |
| `Dockerfile`, `.dockerignore`, `docker-compose.yml` | The container |

This slice has no sample. The commands themselves are the demo.

## Steps to run

1. Start Qdrant and bring the search up to date:

   ```powershell
   docker compose up -d
   dotnet run --project src\Rag.Cli -- ingest
   ```

2. Pretend a policy was deleted. Rename it, so that you can bring it back:

   ```powershell
   Rename-Item data\us-policies\us-travel.pdf us-travel.bak
   dotnet run --project src\Rag.Cli -- ingest
   dotnet run --project src\Rag.Cli -- search --user us "TR-210"
   dotnet run --project src\Rag.Cli -- purge
   ```

   Don't run `purge --yes` here, or step 3 has to process the PDF again.

3. Bring it back:

   ```powershell
   Rename-Item data\us-policies\us-travel.bak us-travel.pdf
   dotnet run --project src\Rag.Cli -- ingest
   ```

4. Measure the search:

   ```powershell
   dotnet run --project src\Rag.Cli -- evaluate
   ```

5. Run the pipeline in its container and read its log. Press Ctrl+C to leave the log:

   ```powershell
   docker compose --profile pipeline up -d --build
   docker compose logs -f pipeline
   ```

6. Stop the container. Qdrant keeps running:

   ```powershell
   docker compose stop pipeline
   ```

7. Run the tests:

   ```powershell
   dotnet test --solution EnterpriseRag.slnx
   ```

To see scheduled runs without waiting for a day, add `PIPELINE_SCHEDULE=*/2 * * * *` to `.env` and repeat step 5. It then runs every 2 minutes. The five parts of a schedule are minute, hour, day, month and weekday.

## Expected output

| Step | Result |
|---|---|
| 1 | `Done: 10 unchanged` if you finished slice 5, otherwise the new PDFs are listed as `Added` |
| 2 | `Hidden    us-policies/us-travel.pdf`. No result comes from the travel policy. `purge` counts 45 hidden chunks |
| 3 | `Restored  us-policies/us-travel.pdf: version 1` |
| 4 | All three targets are met |
| 5 | One line for each PDF, then a summary |

The summary in step 5, shortened:

```text
{"time":"2026-12-28T14:02:00Z","event":"run_finished","details":{"seconds":0.1,"counts":{"added":0,"updated":0, ... "unchanged":10}}}
{"time":"2026-12-28T14:02:00Z","event":"waiting","details":{"next_run":"2026-12-29T02:00:00+00:00"}}
```

## How good is the search?

A question counts as answered when a chunk from the right document contains the answer.

| Mode | Right chunk first | Right chunk in the top 5 |
|---|---|---|
| Semantic | 24 of 30 | 28 of 30 |
| Keyword | 17 of 30 | 25 of 30 |
| Hybrid (default) | 20 of 30 | 27 of 30 |

| Target | Result |
|---|---|
| Hybrid finds the right chunk in the top 5 for at least 90% | Met, but only just: exactly 90% |
| 95% of searches finish within 2 seconds | Met: 0.35 seconds |
| Nobody sees a restricted result | Met: none among 1,326 results from 315 searches |

The questions were written before any search was run, and nothing was changed afterwards to improve the result.

Hybrid misses these three:

| Question | Why |
|---|---|
| "Can I get travel cover for an illness I already have?" | The policy calls it an "existing medical condition" |
| "What happens if I insure my belongings for too little?" | The policy says "sum insured", so few words match |
| "How warm must I keep the house in winter while I am away?" | The answer is one sentence in a section about water pipes |

They share a cause: the question uses other words than the policy. In Stage B, a language model could rewrite the question first, or sort the results again.

## Acceptance checks

| Check | How |
|---|---|
| Adding, changing, deleting and restoring a PDF each has the right effect | Steps 1 to 3 |
| A run without changes makes no Azure calls and no duplicates | Run `ingest` twice. Everything is `Unchanged` |
| Purge removes only hidden chunks | After step 3, `purge` finds none |
| The container gives the same chunks as Windows | All 389 chunks were compared and are identical |
| The [targets](../non-functional-requirements.md#targets) are met | Step 4 |
| Tests pass | `dotnet test` ends with exit code 0 |

## Common questions

**Why keep hidden chunks at all?**
They let you undo a mistake. In step 3 the policy came back without calling Azure.

**Do hidden chunks have a cost?**
They take space, and they slightly change keyword scores, because BM25 still counts their words. With a hidden copy of every document, 2 of 30 keyword result lists changed their order. After purging, all scores were exactly as before.

**Semantic search did better than hybrid. Why isn't it the default?**
The difference is one question of 30 in the top 5, which is too small to decide. Semantic search also can't find codes: it missed `HO-120`.

**Is the minimum score of 0.25 right?**
It fits these questions. All 5 without an answer return nothing in semantic search, and the lowest score of a right chunk is 0.286. That is close to the limit, so measure again when real documents are added.

**I changed the code that splits documents, but `ingest` says "Unchanged". Why?**
It compares the PDFs, not the code. Run `ingest --force`, then `purge --yes`.

**I changed `folders.json`, but the container still uses the old rules. Why?**
The file is part of the image. Run step 5 again to build a new one.

**What if Azure can't be reached at 02:00?**
The app tries again after 1, 5 and 15 minutes. If that fails too, it waits for the next scheduled run.

**Can I run `ingest` while the container is running?**
Yes, but not while it is in the middle of a run. Nothing stops both from storing the same document at once.
