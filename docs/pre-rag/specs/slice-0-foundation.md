# Slice 0: Foundation

**Status:** built

## Goal

A safe repository, a running Qdrant and one small app that shows the whole Pre-RAG workflow.

## What you will learn

- What chunks, embeddings, vectors and collections are, and how they connect
- What a similarity score tells you, and what it doesn't
- Why fixed-size chunks aren't good enough for policy documents

## Design and reasons

| Choice | Reason |
|---|---|
| The demo is one file | You can read the workflow from top to bottom |
| Fixed text in the PDF | You can check every search result against text you know |
| Chunks of 60 words with 15 words of overlap | Small enough to see several chunks on one page |
| Its own `demo` collection, recreated on each run | No duplicates, and no mixing with real data later |
| Qdrant listens on `127.0.0.1` only | The local server has no API key, so other machines must not reach it |
| Package versions kept in one file | Every project and demo uses the same versions |

## Files

| File | Purpose |
|---|---|
| `samples\00-mini-rag.cs` | The demo |
| `docker-compose.yml` | Runs Qdrant and keeps its data between restarts |
| `.env.example` | Shows the settings you need |
| `.gitignore` | Keeps `.env` and build output out of Git |
| `global.json` | Sets the .NET SDK version and the test runner |
| `Directory.Build.props` | Settings shared by all projects |
| `Directory.Packages.props` | Package versions, with notes on the ones that must not change |
| `src\Rag.Core`, `src\Rag.Cli`, `tests\Rag.Tests` | Empty projects, filled from slice 1 |

## Steps to run

You need Windows, the .NET 10 SDK, Docker Desktop and an Azure OpenAI embedding deployment. On other systems, the PDF step needs extra font setup.

1. If you don't have a `.env` file yet, copy `.env.example` to `.env`. Fill in your values.
2. Start Qdrant:

   ```powershell
   docker compose up -d
   ```

3. Run the demo from the repository's root folder:

   ```powershell
   dotnet run samples\00-mini-rag.cs
   ```

4. Type a question, such as `Is flood damage covered?`. Press Enter on an empty line to finish.

You can also open the Qdrant dashboard at <http://localhost:6333/dashboard> and look inside the `demo` collection.

## Expected output

Scores and vector values may differ slightly.

```text
[1/6] Create PDF: C:\...\data\00-mini-rag.pdf
[2/6] Read text: 1033 characters
[3/6] Split into chunks: 4 chunks of up to 60 words, 15 words shared with the previous one
[4/6] Embed: 4 vectors of 1536 numbers
     Chunk 1 starts with: [0.0191, 0.0089, 0.0733, 0.0471, ...]
[5/6] Store in Qdrant: 4 points in collection 'demo'
[6/6] Ask a question: type one, or press Enter to finish

Question: Is flood damage covered?

Closest chunks to: Is flood damage covered?

  score 0.662 | chunk 2
  accidental water damage, such as a burst pipe. We do not cover flood, rising ground water, ...
```

## Acceptance checks

| Check | How |
|---|---|
| `.env` is ignored | `git check-ignore .env` prints `.env` |
| The solution builds | `dotnet build EnterpriseRag.slnx` |
| Qdrant is running | The dashboard opens |
| The right chunk is found | Ask about flood damage. The top result says flood isn't covered |
| No duplicates | Run the demo twice. Step 5 still shows 4 points |
| Clear error messages | Stop Qdrant with `docker compose stop` and run the demo. It tells you how to start Qdrant |

`dotnet test` reports zero tests and exit code 8 for now. The first tests arrive in slice 1.

## Common questions

**Why split the document into chunks?**
One embedding for a whole document mixes all its topics together. Small chunks let the search point to the exact passage.

**Why 1536 numbers?**
That is the size `text-embedding-3-small` produces. A collection accepts only one size, so changing to a model with a different size means embedding everything again.

**What does the score mean?**
It ranks results against each other. It is not a percentage or a measure of confidence.

**Why do I get results for a question the document can't answer?**
Vector search always returns the closest chunks, even when none are relevant. Try `Who won the football match?` and compare the scores.

**Why does chunk 2 start in the middle of a sentence?**
Fixed-size chunking counts words and ignores headings and sentences. Slice 1 fixes this by splitting at headings.

**Why doesn't it answer in full sentences?**
This stage only finds text. Writing an answer from it is Stage B.
