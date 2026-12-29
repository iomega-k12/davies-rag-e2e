# Security

## Report a problem

Please don't open a public issue. Use GitHub's private form instead: [report a vulnerability](https://github.com/iomega-k12/davies-rag-e2e/security/advisories/new).

Tell us:

- What somebody could do with the problem
- The steps to repeat it
- Which commit you used

Never include real keys. This is a learning project, so we can't promise a time for an answer or a fix.

Only the latest version on `master` gets fixes.

## What counts

| Please report | Already known |
|---|---|
| A user finds a document they may not see | The users are simulated. Anyone who can run the app can choose any user |
| A key or endpoint appears in a log, an error message or the image | The local Qdrant has no password. It accepts connections from the same machine only |
| A user reads or continues the chat of someone else | The API has no password. It accepts connections from the same machine only |
| A question makes the assistant ignore its rules, change data or show another user's data | The guards aren't perfect. The [results](docs/rag-post-rag/results.md) say how many attacks they stop |
| A PDF makes the app run code or write files | Everyone who can open Qdrant's dashboard sees all documents |

## Not ready for real documents

This is a proof of concept with synthetic data. Before real use it needs at least sign-in, access rules inside Qdrant and a record of who searched for what. See [Needed before production](docs/pre-rag/non-functional-requirements.md#needed-before-production).

Text from the PDFs is sent to your own Azure OpenAI resource to create embeddings, and so is every question in semantic and hybrid search.

Chats are stored in SQL Server as text, with the sources that the user saw. Nothing deletes them automatically. For the weather, only the position of a city goes to Open-Meteo.

If a user asks for an online search, a short query goes to Serper, an outside company. Names, contact details and our own numbers are removed first, but no filter finds every private detail.

## If you published a key by mistake

1. Create a new key in the Azure portal straight away. This makes the old one useless.
2. Then remove it from Git. Deleting the file isn't enough, because the history keeps it.
