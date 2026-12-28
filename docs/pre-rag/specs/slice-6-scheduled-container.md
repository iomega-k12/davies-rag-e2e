# Slice 6: Scheduled container

**Status:** outline. Steps to run and expected output are added just before this slice is built.

## Goal

Run the whole pipeline automatically in a container, and check it against the agreed targets.

## What you will learn

- Processing only what changed
- The difference between hiding data and deleting it
- Measuring search quality with test questions

## Design and reasons

| Choice | Reason |
|---|---|
| Schedule built into the app, daily by default | One container and one setting. A shorter interval suits demos |
| A file hash decides whether a PDF changed | Unchanged files cost nothing |
| Old and deleted content is marked inactive | Nothing is lost by accident. A purge command removes it for good |
| One bad file doesn't stop the run | The rest still gets processed, and the summary lists failures |

## Files involved

`src\Rag.Core`, `src\Rag.Cli`, `tests\Rag.Tests`, a `Dockerfile`, `docker-compose.yml`

## Acceptance checks

- Adding, changing and deleting a PDF each has the right effect
- A run with no changes makes no embedding calls and creates no duplicates
- Purge removes only inactive chunks
- The [non-functional targets](../non-functional-requirements.md#targets) are met

## Common questions

**Why keep inactive chunks at all?**
They let you recover from a mistake.
