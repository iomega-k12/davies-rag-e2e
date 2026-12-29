# Contributing

Questions, bug reports and small improvements are welcome.

## Before you start

- **Found a bug or have a question?** Open an issue. For a bug, say what you ran, what you expected and what happened.
- **Want to change more than a few lines?** Open an issue first, so we can agree on the idea before you spend time on it.
- **Found a security problem?** Don't open an issue. Follow [SECURITY.md](SECURITY.md).

Remove keys, endpoints and personal data from anything you post.

## Set up

Follow the quick start in the [README](README.md#quick-start). To build and test, you need the .NET 10 SDK, but neither Azure nor Docker:

```powershell
dotnet build EnterpriseRag.slnx
dotnet test --solution EnterpriseRag.slnx
```

The user interface has its own tests. They need Node.js 22 or later:

```powershell
cd src\ui
npm ci
npm test
```

## Rules for a pull request

| Rule | Reason |
|---|---|
| One subject for each pull request | It is easier to review |
| The build has no warnings, and all tests pass | Warnings count as errors |
| New behaviour has a test that doesn't call Azure | Everyone can run the tests for free |
| No secrets. Settings belong in `.env`, which Git ignores | The repository is public |
| Synthetic data only. No real customers, companies or policies | Real data can't be taken back once it is public |
| The matching spec in `docs\pre-rag\specs` or `docs\rag-post-rag\specs` is updated | Students follow the specs, so they must match the code |
| Packages have a free, permissive licence | See the non-functional requirements |

If you change how documents are split, searched or answered, or a prompt, run `evaluate all` before and after, and put both results in the pull request. Don't change the test questions to improve the result.

## Style

- One class for each file, and one folder for each step of the workflow
- Comments explain why, not what
- Simple words in documents. Explain a term the first time, or add it to the glossary in the [overview](docs/pre-rag/specs/overview.md#glossary)

## Take care with these

- **`PDFsharp-MigraDoc` stays at 6.2.4.** Later versions have a different licence.
- **`PdfPig` and `Tabula` are upgraded together.** Tabula is built for one version of PdfPig.
- **`generate --reset` rewrites the texts of all documents** and calls the chat model for every section. Git can bring the originals back.

By contributing, you agree that your work is published under the [MIT licence](LICENSE).
